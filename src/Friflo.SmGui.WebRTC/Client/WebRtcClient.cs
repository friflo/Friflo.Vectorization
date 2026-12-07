// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Buffers;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Friflo.SmGui.RTC;
using Friflo.SmGui.Session;

// ReSharper disable MergeIntoPattern
// ReSharper disable SuggestVarOrType_BuiltInTypes
// ReSharper disable ConvertToAutoPropertyWithPrivateSetter
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WebRTC;


internal sealed class WebRtcClient : SmClient
{
    private             PeerConnection?     connection;
    private             DataChannel?        dataChannel;
    private             WsDoubleBuffer?     doubleBuffer;
    
    private readonly    MemoryStream        outputStream        = new();
    private readonly    DeflateStream       statefulCompressor;
    private readonly    ClientRegistry      clientRegistry;

    internal WebRtcClient(PeerConnection connection, DataChannel dataChannel, SmSessionLoop loop, ClientRegistry clientRegistry)
    : base(loop)
    {
        this.connection     = connection;
        statefulCompressor  = new DeflateStream(outputStream, CompressionLevel.Fastest, leaveOpen: true);
        doubleBuffer        = new WsDoubleBuffer(this);
        // compressor = new DeflaterOutputStream(outputStream, deflater) { IsStreamOwner = false };
        
        this.dataChannel    = dataChannel;
        this.clientRegistry = clientRegistry;
        // dataChannel.maxPacketLifeTime = 1;
        // dataChannel.maxRetransmits = 0;
        dataChannel.onmessage   += OnMessage;
        dataChannel.onclose     += OnClose;
    }
    
    public override void Dispose()
    {
        connection?.close();
        connection      = null;
        doubleBuffer?.Dispose();
        doubleBuffer    = null!;
        dataChannel     = null;
    }
    
    protected override void ResetSession() {
        doubleBuffer?.ResetBuffer();
        base.ResetSession();
    }
    
    internal void EnqueueConnected()
    {
        TryEnqueueAppEvent(LoopEventType.WebsocketConnected, this, default);
        AddClientRegistry(clientRegistry);
    }
    
    public override UiType UiType => UiType.WebRtcGui;

    protected override ValueTask<int> SendAsync(SmSendMessage message, CancellationToken cancellationToken)
    {
        var exception = new InvalidOperationException("currently not required");
        return ValueTask.FromException<int>(exception);
    }
    
    private static byte[] CompressMessage(DeflateStream compressor, ReadOnlyMemory<byte> rawData, out int length)
    {
        var memoryStream = (MemoryStream)compressor.BaseStream;
        memoryStream.Position = 0;
        memoryStream.SetLength(0);

        Span<byte> lengthSpan = stackalloc byte[sizeof(int)];
        MemoryMarshal.Write(lengthSpan, rawData.Length);
        memoryStream.Write(lengthSpan);
        
        compressor.Write(rawData.Span);
        compressor.Flush();
        
        // outputStream.Write(SyncFlushTail);
        
        length = (int)memoryStream.Length;
        
        if (memoryStream.TryGetBuffer(out var buffer)) {
            var array = buffer.Array; 
            if (array != null) {
                return array;
            }
        }
        return memoryStream.ToArray();
    }
    
    // private byte[] sendBuffer = [];

    
    protected override int Send(SmSendMessage message)
    {
        if (message.IsEmpty) {
            return 0;
        }
        if (doubleBuffer == null || dataChannel?.readyState != DataChannelState.open) {
            return 0;
        }
        // var sendBuffer = CompressMessageSharpZipLib(message.buffer, out int length);
        var sendBuffer = CompressMessage(statefulCompressor, message.buffer, out int length);
        
        /* var length = message.Length;
        if (sendBuffer.Length < length) {
            sendBuffer = new byte[length];
        } 
        message.buffer.CopyTo(new Memory<byte>(sendBuffer)); */

        // RTCDataChannel.send(byte[] data, int offset, int count) does not store a reference to passed data.
        // It creates multiple small byte[1020] arrays to ensure they fit in an MTU (Maximum Transmission Unit, 1200 in SIPSorcery).
        dataChannel.send(sendBuffer, 0, length);
        
        /* doubleBuffer.AppendMessage(message);
        if (dataChannel.bufferedAmount == 0) {
            FlushPendingBuffer();
        } */
        return length;
    }

    protected override void SendCommand(SmSendCommand command) {
        if (dataChannel?.readyState != DataChannelState.open) {
            return;
        }
        dataChannel?.send(command.payload);
    }

    private void FlushPendingBuffer()
    {
        var buffer = doubleBuffer!;
        buffer.Swap();

        if (buffer.PendingLength > 0 && dataChannel?.readyState == DataChannelState.open) {
            dataChannel.send(buffer.Data, 0, buffer.PendingLength);

            buffer.Clear();
        }
    }
    
    private void OnClose()
    {
        RemoveClientRegistry(clientRegistry);
        TryEnqueueSessionEvent(LoopEventType.WebsocketDisconnected, default);
        // Console.WriteLine($"RTCDataChannel closed");
    }
    
    private void OnMessage (DataChannel dc, DataChannelPayloadProtocols protocol, byte[] data)
    {
        // var debugMsg = System.Text.Encoding.UTF8.GetString(data);
        // Console.WriteLine($"Received from client: {debugMsg}");
        
        byte[] buffer = ArrayPool<byte>.Shared.Rent(256);
        Array.Copy(data, 0, buffer, 0, data.Length);
        var payload = new Payload(buffer, data.Length);
        
        TryEnqueueSessionEvent(LoopEventType.WebsocketInput, payload);
    }
}