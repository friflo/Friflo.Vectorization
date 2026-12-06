// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if !RTC_BROWSER

using System;
using System.Threading.Tasks;
using SIPSorcery.Net;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.RTC.SIP;


internal sealed class SipPeerConnection : PeerConnection, IDisposable
{
    private  readonly   RTCPeerConnection       native;
    private  readonly   Action<RTCIceCandidate> iceCandidateHandler;
    
    public   override   string?                 ToString() => native.ToString();
    
    internal SipPeerConnection() {
        native = new RTCPeerConnection();
        iceCandidateHandler = sipCandidate => {
            var candidate = new IceCandidate { native = sipCandidate };
            RaiseIceCandidate(candidate);
        };
        native.onicecandidate += iceCandidateHandler;
    }
    
    public void Dispose()
    {
        native.onicecandidate -= iceCandidateHandler;
        native.Dispose();
    }
    
    internal override Task<SessionDescriptionInit> createAnswer()
    {
        var sipInit = native.createAnswer();
        var result = new SessionDescriptionInit { native = sipInit, sdp = sipInit.sdp };
        return Task.FromResult(result);
    }
    
    internal override async Task<DataChannel> createDataChannel(string label, int channelId)
    {
        var init = new RTCDataChannelInit { negotiated = true, id = (ushort)channelId, ordered = true };
        var dataChannel = await native.createDataChannel(label, init);
        return new SipDataChannel(label, dataChannel);
    }
    
    internal override Task setLocalDescription(SessionDescriptionInit init)
    {
        var sipInit = (RTCSessionDescriptionInit)init.native;
        return native.setLocalDescription(sipInit);
    }
        
    internal override Task<int> setRemoteDescription(SessionDescriptionInit init)
    {
        var sipInit = (RTCSessionDescriptionInit)init.native;
        var result = (int)native.setRemoteDescription(sipInit);
        return Task.FromResult(result);
    }
    
    internal override Task addIceCandidate(IceCandidateInit init)
    {
        var sipInit = (RTCIceCandidateInit?)init.native;
        native.addIceCandidate(sipInit);
        return Task.CompletedTask;
    }
    
    internal override Task close()
    {
        native.Dispose(); // calls native.close()
        return Task.CompletedTask;
    }
}

#endif
