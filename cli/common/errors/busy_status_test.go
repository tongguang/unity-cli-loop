package clierrors

import (
	"encoding/json"
	"testing"
)

// Verifies the busy message falls back to the server text when either tool name is unknown.
func TestUnityServerBusyMessageFallsBackWithoutToolNames(t *testing.T) {
	cases := []struct {
		name             string
		data             serverBusyErrorData
		requestedCommand string
	}{
		{name: "running tool unknown", data: serverBusyErrorData{RequestedToolName: "compile"}},
		{name: "requested tool unknown", data: serverBusyErrorData{RunningToolName: "run-tests"}},
	}

	for _, testCase := range cases {
		t.Run(testCase.name, func(t *testing.T) {
			got := unityServerBusyMessage("server busy", testCase.data, testCase.requestedCommand)
			if got != "server busy" {
				t.Fatalf("expected fallback message, got %q", got)
			}
		})
	}
}

// Verifies the busy message for a compile Unity holds until Play Mode ends tells the caller to leave
// Play Mode instead of waiting for the compile to complete.
func TestUnityServerBusyMessage_WhenCompileHeldInPlayMode_SaysToLeavePlayMode(t *testing.T) {
	data := decodeServerBusyErrorData(json.RawMessage(
		`{"runningToolName":"unity-compile","requestedToolName":"execute-dynamic-code","isPlaying":true,"isCompiling":true,"isCompileHeldUntilPlayModeEnds":true}`))

	got := unityServerBusyMessage("server busy", data, "")
	want := "'execute-dynamic-code' was not executed because Tuanjie is waiting for Play Mode to end before compiling scripts (Recompile After Finished Playing). Leave Play Mode with `tloop control-play-mode --action Stop`, then run the command once more."
	if got != want {
		t.Fatalf("message = %q, want %q", got, want)
	}
}
