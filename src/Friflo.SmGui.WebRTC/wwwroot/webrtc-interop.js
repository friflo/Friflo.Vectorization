// webrtc-interop.js
// noinspection JSUnusedGlobalSymbols

let WasmPeerConnection  = null;
let WasmDataChannel     = null;
let Module              = null;
let WasmTimer           = null;
let WasmRuntime         = null;

/**
 * Initializes SmGui WebRTC WASM for the passed .NET runtime.
 * 
 * Example usage in your index.html
 * ```html
<body>
    <script type="module">
    import { dotnet }                   from './_framework/dotnet.js';
    import { initializeSmGuiWebRTC }    from './webrtc-interop.js';

    // Create .NET WebAssembly Runtime
    const runtime = await dotnet.create();

    await initializeSmGuiWebRTC(runtime);
    </script>
</body>
 * ```
 */

let receiveSize    = 4 * 1024;
let receivePointer = null;

export async function initializeSmGuiWebRTC(dotnetRuntime) {
    try {
        const exports = await dotnetRuntime.getAssemblyExports("Friflo.SmGui.WebRTC.dll");
        
        WasmPeerConnection      = exports.Friflo.SmGui.RTC.WASM.WasmPeerConnection;
        WasmDataChannel         = exports.Friflo.SmGui.RTC.WASM.WasmDataChannel;
        const WasmRtcFactory    = exports.Friflo.SmGui.RTC.WASM.WasmRtcFactory;
        //
        WasmTimer               = exports.Friflo.SmGui.WebRTC.WasmTimer;
        WasmRuntime             = exports.Friflo.SmGui.WebRTC.WasmRuntime;
        
        Module = dotnetRuntime.Module;

        receivePointer = WasmDataChannel.AllocBuffer(receiveSize);
        
        await WasmRtcFactory.InitializeAsync();
        
        console.log("SmGui WebRTC initialization successful.");
        
        onmessage = function (e) {
            if (e.data === 'eventReady') {
                WasmRuntime.ProcessEvents();
            }
        }
    } catch (err) {
        console.error("SmGui WebRTC initialization failed. Error:", err);
    }    
}

// --- WasmPeerConnection Interop ---

export function createPeerConnection() {
    return new RTCPeerConnection({
        iceServers: [{ urls: 'stun:stun.l.google.com:19302' }]
    });
}

export async function createAnswer(pc) {
    return await pc.createAnswer();
}

export async function createDataChannel(pc, label, channelId) {
    return await pc.createDataChannel(label, { ordered: true, negotiated: true, id: channelId });
}

export function getSdp(pc, description) {
    return description.sdp;
}

export async function setLocalDescription(pc, description) {
    await pc.setLocalDescription(description);
}

export async function setRemoteDescription(pc, description) {
    await pc.setRemoteDescription(description);
}

export async function addIceCandidate(pc, candidate) {
    await pc.addIceCandidate(candidate);
}

export async function close(pc) {
    await pc.close();
}

export function registerPeerConnectionCallbacks(instanceId, pc) {
    pc.onicecandidate = (event) => {
        if (event.candidate) {
            WasmPeerConnection.HandleIceCandidateCallback(instanceId, event.candidate)
                .catch(err => console.error("HandleIceCandidateCallback failed", err));
        }
    };
}


// --- WasmDataChannel Interop ---
export function getState(channel) {
    return channel.readyState;
}

export function getOrdered(channel) {
    return channel.ordered;
}

export function sendString(channel, message) {
    if (channel.readyState === "open") {
        channel.send(message);
        return true;
    }
    return false;
}

/* export function sendBinary(channel, ptr, offset, length) {
    if (channel.readyState === "open") {
        const memoryBuffer = Module.HEAPU8.buffer;
        const view = new Uint8Array(memoryBuffer, ptr + offset, length);
        channel.send(view);
        return true;
    }
    return false;
} */
export function sendBinary(channel, data, offset, length) {
    if (channel.readyState === "open") {
        const view = data.subarray(offset, offset + length);
        channel.send(view);
        return true;
    }
    return false;
}

function dispatchToWasm(instanceId, protocol, byteArray)
{
    // Re-create view from current linear memory so a memory.grow never leaves a detached buffer
    const memoryBuffer = Module?.HEAPU8?.buffer;
    if (!receivePointer || receiveSize <= 0 || !memoryBuffer) {
        return null;
    }
    const receiveBuffer = new Uint8Array(memoryBuffer, receivePointer, receiveSize);
    if (!receiveBuffer || byteArray.length > receiveBuffer.length) {
        console.error("Receive buffer too small");
        return;
    }
    // Copy data directly into the preallocated WASM memory
    receiveBuffer.set(byteArray);

    // Notify C# that new data is available
    WasmDataChannel.HandleMessageCallback(
        instanceId,
        protocol,
        receivePointer,
        byteArray.length
    ).catch(err => console.error("HandleMessageCallback failed", err));
}

const textEncoder = new TextEncoder();

export function registerDataChannelCallbacks(instanceId, channel) {
    channel.onopen = () => {
        WasmDataChannel.HandleStateChangeCallback(instanceId, channel.readyState)
            .catch(err => console.error("HandleStateChangeCallback failed", err));
    };
    channel.onclose = () => {
        WasmDataChannel.HandleCloseCallback(instanceId)
            .catch(err => console.error("HandleCloseCallback failed", err));
    };
    channel.onmessage = (event) => {
        const data = event.data;

        // Check if data is binary (ArrayBuffer or Blob) or a string
        if (typeof data === 'string') {
            // If your protocol supports string messages or text payload,
            // map it appropriately (assuming protocol 0 or similar for text, adjust as needed)
            const byteArray = textEncoder.encode(data);
            dispatchToWasm(instanceId, 0, byteArray);
            return;
        }

        if (data instanceof ArrayBuffer) {
            // Binary data (ArrayBuffer) -> convert to Uint8Array
            const byteArray = new Uint8Array(data);
            dispatchToWasm(instanceId, 1, byteArray);
            return;
        }

        // Fallback for Blob -> convert to Uint8Array asynchronously
        data.arrayBuffer().then((buffer) => {
            const byteArray = new Uint8Array(buffer);
            dispatchToWasm(instanceId, 1, byteArray);
        });
    };
}

// --- WasmRtcFactory Interop ---
export function createSessionDescription(type, sdp) {
    return { type: type, sdp: sdp };
}

export function candidateToJson(candidate) {
    return JSON.stringify(candidate);
}

export function parseJsonToObj(json) {
    return JSON.parse(json);
}


// --- WasmTimer Interop ---
export function createTimer(instanceId)
{
    const worker = new Worker('timer.js');
    worker.onmessage = function (e) {
      if (e.data === 'tick') {
        WasmTimer.HandleTimerCallback(instanceId);
      }
    };
    return worker;
}

export function startTimer(timer)
{
    timer.postMessage("startTimer");
}

export function stopTimer(timer)
{
    timer.postMessage("stopTimer");
}


// --- WasmRuntime Interop ---
export function setEventReady() {
    postMessage('eventReady');
}