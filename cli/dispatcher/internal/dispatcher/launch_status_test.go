package dispatcher

import (
	"bufio"
	"encoding/json"
	"os"
	"path/filepath"
	"testing"

	"github.com/hatayama/unity-cli-loop/common/project"
	"github.com/hatayama/unity-cli-loop/common/unityipc"
	"github.com/hatayama/unity-cli-loop/common/unityprocess"
)

// Verifies both launch probes read the project's status and tolerate older or invalid replies.
func TestLaunchReadsEditorStatus(t *testing.T) {
	for _, tc := range []struct {
		name   string
		result string
		stall  float64
		known  bool
		count  int
	}{
		{"stalled", `{"SecondsSinceLastMainThreadTick":31.5,"CompileErrorCount":3}`, 31.5, true, 3},
		{"fresh tick", `{"SecondsSinceLastMainThreadTick":0}`, 0, true, 0},
		{"older package", `{}`, 0, false, 0},
		{"invalid readings", `{"SecondsSinceLastMainThreadTick":"unknown","CompileErrorCount":-1}`, 0, false, 0},
	} {
		t.Run(tc.name, func(t *testing.T) {
			root := createLaunchTestProject(t)
			serveLaunchStatus(t, root, tc.result)
			if stall, ok := readEditorMainThreadStall(t.Context(), root); stall != tc.stall || ok != tc.known {
				t.Fatalf("stall = (%v, %v), want (%v, %v)", stall, ok, tc.stall, tc.known)
			}
			if count := readEditorCompileErrorCount(t.Context(), root); count != tc.count {
				t.Fatalf("compile errors = %d, want %d", count, tc.count)
			}
		})
	}
}

// Each probe opens a separate connection to the same project endpoint.
func serveLaunchStatus(t *testing.T, root, result string) {
	t.Helper()
	projectConn, err := project.ResolveConnection(root, root)
	if err != nil {
		t.Fatal(err)
	}
	listener, err := listenForLaunchStatus(projectConn.Endpoint.Address)
	if err != nil {
		t.Fatal(err)
	}
	t.Cleanup(func() { _ = listener.Close() })
	go func() {
		for range 2 {
			conn, err := listener.Accept()
			if err != nil {
				return
			}
			raw, err := unityipc.Read(bufio.NewReader(conn))
			var request struct{ Method string }
			if err == nil && json.Unmarshal(raw, &request) == nil && request.Method == "get-editor-status" {
				_ = unityipc.Write(conn, []byte(`{"jsonrpc":"2.0","id":1,"result":`+result+`}`))
			}
			_ = conn.Close()
		}
	}()
}

// Verifies an invalid project and an Editor that has not started its server have no readings.
func TestLaunchStatusUnavailable(t *testing.T) {
	for _, root := range []string{t.TempDir(), createLaunchTestProject(t)} {
		if stall, ok := readEditorMainThreadStall(t.Context(), root); stall != 0 || ok {
			t.Fatalf("unexpected stall reading (%v, %v)", stall, ok)
		}
		if count := readEditorCompileErrorCount(t.Context(), root); count != 0 {
			t.Fatalf("unexpected compile errors: %d", count)
		}
	}
}

// Verifies only a fresh launch trusts an unidentified log and reuse finds the project's rotated log.
func TestLaunchEditorLogPathChecksProjectOnReuse(t *testing.T) {
	root := createLaunchTestProject(t)
	home := t.TempDir()
	t.Setenv("HOME", home)
	t.Setenv("LOCALAPPDATA", home)
	current := unityprocess.DefaultEditorLogPath()
	if err := os.MkdirAll(filepath.Dir(current), 0o700); err != nil {
		t.Fatal(err)
	}
	writeLaunchLogFileForTest(t, current, "Starting Editor")
	if got := launchEditorLogPath(root, launchWatchedEditor{startedHere: true}); got != current {
		t.Fatalf("new Editor log = %q, want %q", got, current)
	}
	if got := launchEditorLogPath(root, launchWatchedEditor{}); got != "" {
		t.Fatalf("reused Editor claimed unidentified log %q", got)
	}
	previous := filepath.Join(filepath.Dir(current), "Editor-prev.log")
	writeLaunchLogFileForTest(t, previous, "Successfully changed project path to: "+root+"\r\n")
	if got := launchEditorLogPath(root, launchWatchedEditor{}); got != previous {
		t.Fatalf("reused Editor log = %q, want %q", got, previous)
	}
}
