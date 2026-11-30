// Replaced by InputEventQueue.
//
// The old InputEventSink pumped and dispatched on a background task.
// For the new frame pipeline, input is drained and dispatched deterministically
// on the frame loop thread.
