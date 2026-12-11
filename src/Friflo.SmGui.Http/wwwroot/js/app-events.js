// @ts-check
// app-events.js
import { socket } from './socket.js';
import { canvas } from './app.js';

let boundCanvas = null;

// Send current canvas dimensions in physical GPU pixels as text stream
export function sendInitGui(canvas) {
    if (!socket.isReady() || !canvas) return;

    const width  = canvas.width;
    const height = canvas.height;

    // Key-value text payload matching C# ReadOnlySpan parser
    socket.send(`canvasWidth=${width};canvasHeight=${height};`);
}

// Resize Canvas to physical GPU pixels (HiDPI/Retina aware)
function initCanvasResize(canvas) {
    if (!canvas) return;

    const resizeObserver = new ResizeObserver((entries) => {
        for (const entry of entries) {
            let width;
            let height;

            // Direct query of native physical display pixels (1:1 hardware pixel match)
            if (entry.devicePixelContentBoxSize && entry.devicePixelContentBoxSize.length > 0) {
                width  = entry.devicePixelContentBoxSize[0].inlineSize;
                height = entry.devicePixelContentBoxSize[0].blockSize;
            } else {
                // Fallback for browsers without devicePixelContentBoxSize support
                const dpr = window.devicePixelRatio || 1;
                const rect = canvas.getBoundingClientRect();
                width  = Math.round(rect.width * dpr);
                height = Math.round(rect.height * dpr);
            }
            
            // Update canvas dimensions and notify C# backend if resolution changed
            if (canvas.width !== width || canvas.height !== height) {
                canvas.width  = width;
                canvas.height = height;
                sendInitGui(canvas);
            }
        }
    });

    resizeObserver.observe(canvas);
}


// Map C# MouseCursor enum values to standard CSS cursor strings
const MOUSE_CURSORS = [
    'default',      // 0: Arrow
    'ns-resize',    // 1: ResizeN
    'ns-resize',    // 2: ResizeS
    'ew-resize',    // 3: ResizeE
    'ew-resize',    // 4: ResizeW
    'nwse-resize',  // 5: ResizeNW
    'nwse-resize',  // 6: ResizeSE
    'nesw-resize',  // 7: ResizeNE
    'nesw-resize'   // 8: ResizeSW
];

export function updateMouseCursor(canvas, cursorIndex) {
    if (!canvas) return;

    const cssCursor = MOUSE_CURSORS[cursorIndex] || 'default';
    
    if (canvas.style.cursor !== cssCursor) {
        canvas.style.cursor = cssCursor;
    }
}

// Attach all Window & Canvas Event Listeners (Resize, Pointer, Keyboard)
export function initGuiEventListeners(canvas) {
    boundCanvas = canvas;

    // Prevent default touch gestures (pinch-zoom, scrolling) on canvas
    canvas.style.touchAction = 'none';

    // Helper to calculate exact physical GPU pixel coordinates relative to canvas
    const getCanvasCoords = (e) => {
        const rect = canvas.getBoundingClientRect();
        const dpr = window.devicePixelRatio || 1;
        const x = (e.clientX - rect.left) * dpr;
        const y = (e.clientY - rect.top) * dpr;
        return { x: Math.round(x), y: Math.round(y) };
    };

    // 1. Resize Listener
    initCanvasResize(canvas);

    
    let lastPointerEvent = null;
    let isPointerFrameScheduled = false;

    canvas.addEventListener('pointermove', (e) => {
        lastPointerEvent = e;
    
        if (!isPointerFrameScheduled) {
            isPointerFrameScheduled = true;
    
            requestAnimationFrame(() => {
                isPointerFrameScheduled = false;
    
                if (!socket.isReady()) return;
    
                const { x, y } = getCanvasCoords(lastPointerEvent);
                socket.send(`evt=mousemove;mouseX=${x};mouseY=${y};`);
                
                // const time = (performance.timeOrigin + performance.now()) * 1e6; // high precision Unix time in nanoseconds
                // socket.send(`evt=mousemove;mouseX=${x};mouseY=${y};rttStart=${time}`);
            });
        }
    });

    canvas.addEventListener('pointerdown', (e) => {
        if (!socket.isReady()) return;

        // Capture pointer events even if touch moves outside canvas boundaries
        canvas.setPointerCapture(e.pointerId);

        const { x, y } = getCanvasCoords(e);
        socket.send(`evt=mousedown;button=${e.button + 1};mouseX=${x};mouseY=${y};`);
    });

    canvas.addEventListener('pointerup', (e) => {
        if (!socket.isReady()) return;

        if (canvas.hasPointerCapture(e.pointerId)) {
            canvas.releasePointerCapture(e.pointerId);
        }

        const { x, y } = getCanvasCoords(e);
        socket.send(`evt=mouseup;button=${e.button + 1};mouseX=${x};mouseY=${y};`);
    });
    
    window.addEventListener('wheel', (e) => {
        if (!socket.isReady()) return;
        
        // Prevent default page scrolling if canvas should capture all scroll events
        e.preventDefault();
    
        socket.send(`evt=wheel;deltaX=${e.deltaX};deltaY=${e.deltaY};deltaMode=${e.deltaMode};`);
    }, { passive: true });

    // 3. Keyboard Input Listeners
    window.addEventListener('keydown', (e) => {
        if (!socket.isReady()) return;
        
        if (e.key === 'Tab') e.preventDefault()

        socket.send(`evt=keydown;key=${e.key};code=${e.code};`);
    });

    window.addEventListener('keyup', (e) => {
        if (!socket.isReady()) return;

        socket.send(`evt=keyup;key=${e.key};code=${e.code};`);
    });
}


// Persistent Single Source of Truth on CPU and separate Staging Buffer
export let masterVertices   = new Uint8Array(0);
let masterByteLength        = 0;
let stagingVerticesBuffer   = new Uint8Array(0);

/**
 * Applies binary diffs (modify, insert, remove) onto the CPU master vertex state.
 *
 * @param {Uint8Array} uint8Data        - The incoming binary WebSocket packet buffer.
 * @param {DataView} view               - DataView mapped to the incoming packet buffer for reading change structures.
 * @param {number} changeOffset         - Byte offset in the buffer where the array of SeqChange structures begins.
 * @param {number} changeCount          - Total number of diff changes to apply.
 * @param {number} diffVertexCount      - Total number of all vertices for entire frame. Or -1 for full update (no diffs)
 * @param {number} verticesOffset       - Byte offset in the buffer where incoming vertex diff payloads start.
 * @param {number} verticesByteLength   - Byte length of the incoming vertex data slice.
 * @returns {number} masterByteLength
 */
export function applyVertexChanges(uint8Data, view, changeOffset, changeCount, diffVertexCount, verticesOffset, verticesByteLength) {
    const BYTES_PER_QUAD = 80; // 4 Vertices * 20 Bytes

    // Fast-path: Complete full update (no diffs)
    if (diffVertexCount === -1) {
        if (masterVertices.byteLength < verticesByteLength) {
            const alignedLength = (verticesByteLength + 1024 + 3) & ~3;
            masterVertices = new Uint8Array(alignedLength);
        }
        masterVertices.set(uint8Data.subarray(verticesOffset, verticesOffset + verticesByteLength), 0);
        masterByteLength = verticesByteLength;
        return masterByteLength;
    }
    // Fast-path: Change diffs are empty - nothing to apply
    if (changeCount === 0) {
        return masterByteLength;
    }

    const startMasterQuads = masterByteLength / BYTES_PER_QUAD;
    const targetByteLength = diffVertexCount * 20;

    // Ensure staging buffer has capacity to write the upcoming frame
    if (stagingVerticesBuffer.byteLength < targetByteLength) {
        const alignedLength = (targetByteLength + 1024 + 3) & ~3;
        stagingVerticesBuffer = new Uint8Array(alignedLength);
    }

    const startState  = masterVertices;
    const targetState = stagingVerticesBuffer;

    // Exact logic mirror of C# ApplyChanges<T>
    let readOffsetQuad   = 0;
    let writeOffsetQuad  = 0;
    let diffOffsetByte   = verticesOffset; // Payload in uint8Data starts at verticesOffset
    let readChangeOffset = changeOffset;

    for (let c = 0; c < changeCount; c++) {
        // Read SeqChange (24-bit quadStart, 8-bit type, 32-bit quadLength)
        const quadStart = view.getUint8(readChangeOffset) |
                         (view.getUint8(readChangeOffset + 1) << 8) |
                         (view.getUint8(readChangeOffset + 2) << 16);
        const type = view.getUint8(readChangeOffset + 3);
        const quadLength = view.getInt32(readChangeOffset + 4, true);
        readChangeOffset += 8;

        // 1. Copy unmodified items leading up to this change
        const unmodifiedCount = quadStart - readOffsetQuad;
        if (unmodifiedCount > 0) {
            const unmodifiedBytes = unmodifiedCount * BYTES_PER_QUAD;
            const srcByteOffset   = readOffsetQuad * BYTES_PER_QUAD;
            const dstByteOffset   = writeOffsetQuad * BYTES_PER_QUAD;

            targetState.set(startState.subarray(srcByteOffset, srcByteOffset + unmodifiedBytes), dstByteOffset);

            readOffsetQuad  += unmodifiedCount;
            writeOffsetQuad += unmodifiedCount;
        }

        // 2. Process SeqChangeType
        const changeBytes   = quadLength * BYTES_PER_QUAD;
        const dstByteOffset = writeOffsetQuad * BYTES_PER_QUAD;

        if (type === 1 || type === 2) { // Modify or Insert
            // Copy new/updated payload from diffValues (uint8Data)
            targetState.set(uint8Data.subarray(diffOffsetByte, diffOffsetByte + changeBytes), dstByteOffset);

            diffOffsetByte  += changeBytes;
            writeOffsetQuad += quadLength;

            if (type === 1) { // Modify
                readOffsetQuad += quadLength;
            }
        } else if (type === 3) { // Remove
            readOffsetQuad += quadLength;
        }
    }

    // 3. Copy remaining tail elements if any
    const remainingCount = startMasterQuads - readOffsetQuad;
    if (remainingCount > 0) {
        const remainingBytes = remainingCount  * BYTES_PER_QUAD;
        const srcByteOffset  = readOffsetQuad  * BYTES_PER_QUAD;
        const dstByteOffset  = writeOffsetQuad * BYTES_PER_QUAD;

        targetState.set(startState.subarray(srcByteOffset, srcByteOffset + remainingBytes), dstByteOffset);

        writeOffsetQuad += remainingCount;
    }

    const newByteLength = writeOffsetQuad * BYTES_PER_QUAD;

    if (targetByteLength !== newByteLength) {
        console.error(`invalid vertex length. expect: ${targetByteLength}  was: ${newByteLength}`);
    }

    // Zero-Copy Strategy: (this comment must not be deleted)
    // Perform an atomic pointer swap instead of copying memory via .set().
    // We swap ONLY AFTER fully constructing the new frame in targetState (staging)
    // to ensure masterVertices remains intact if an error occurs mid-processing.
    //
    // Note: If a length mismatch or error occurs during diff processing, we still commit the swap.
    // Subsequent frames quads could repair any partially corrupted vertex state automatically.
    stagingVerticesBuffer = startState;
    masterVertices        = targetState;
    masterByteLength      = targetByteLength;

    return masterByteLength;
}

// ----------------------------------------- host actions -----------------------------------------
export let clearLight = { r: 0.4, g: 0.4, b: 0.4, a: 1.0 };
export let clearDark  = { r: 0.4, g: 0.4, b: 0.4, a: 1.0 };


/** @param {string} data */
export function invokeAction(data) {
    console.log(data);
    const args = data.split("|");
    switch (args[0])
    {
        case "open-url":
            const url = args[1];
            if (url.startsWith("error:") || url.startsWith("log:")) {
                const blob = new Blob([url], { type: "text/plain;charset=utf-8" });
                const objectURL = URL.createObjectURL(blob);
                window.open(objectURL, "_blank");
                if (url.startsWith("error:")) {
                    console.error(url);
                } else {
                    console.log(url);
                }
            } else {
                const parsed = new URL(url, window.location.href);
                if (parsed.protocol === "http:" || parsed.protocol === "https:") {
                    window.open(parsed.href, args[2]);
                }
            }
            break;
        case "set-title":
            document.title = args[1];
            // setWindowTitle(args[1]);
            break;
        case "close-window":
            // Will error if the window was not opened by a script. E.g. by user click on a link. 
            window.close();
            break;
        case "set-clear-color":
            clearLight = parseColor(args[1]);
            clearDark  = parseColor(args[2]);
            break;
        case "set-display-mode":
            switch (args[1]) {
                case "Fullscreen":
                    document.documentElement.requestFullscreen().catch((err) => {
                        console.error(`error activating fullscreen: ${err.message}`);
                    });
                    break;
                case "Windowed":
                    document.exitFullscreen().catch((err) => {
                        console.error(`error leaving fullscreen: ${err.message}`);
                    });
                break;
            }
            break;
        case "copy-to-clipboard":
            const text = data.substring("copy-to-clipboard|".length);
            const _ = copyToClipboard(text);
            break;
        case "init-gui":
            sendInitGui(canvas);
            break;
    }
}

function parseColor(hex) {
    return {
        r: parseInt(hex.substring(0, 2), 16) / 255,
        g: parseInt(hex.substring(2, 4), 16) / 255,
        b: parseInt(hex.substring(4, 6), 16) / 255,
        a: parseInt(hex.substring(6, 8), 16) / 255
    }
}

/** @param {string} text */
async function copyToClipboard(text) {
    if (!text) return;

    try {
        if (navigator.clipboard && navigator.clipboard.writeText) {
            await navigator.clipboard.writeText(text);
        } else {
            fallbackCopyText(text);
        }
    } catch (err) {
        console.error("Failed to copy text: ", err);
    }
}

/**
 * Fallback method using a temporary textarea element for older environments.
 * @param {string} text - The text to copy.
 */
function fallbackCopyText(text) {
    const textArea = document.createElement("textarea");
    textArea.value = text;
    textArea.style.position = "fixed";
    textArea.style.top = "0";
    textArea.style.left = "0";
    textArea.style.opacity = "0";
    
    document.body.appendChild(textArea);
    textArea.focus();
    textArea.select();

    try {
        document.execCommand('copy');
    } catch (err) {
        console.error("Fallback: Unable to copy", err);
    }

    document.body.removeChild(textArea);
}