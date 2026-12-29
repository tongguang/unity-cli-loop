package unityprocess

import (
	"encoding/base64"
	"testing"
)

// Verifies a macOS Editor that tloop launch started in batch mode is listed with its project path and the Batch mark.
func TestMatchMacUnityProcessKeepsBatchEditorStartedByTloop(t *testing.T) {
	process, matched := matchMacUnityProcess(
		321,
		[]string{macEditorForTest, "-batchmode", "-projectPath", "/work/game", "-launchedByTloop"},
	)
	if !matched {
		t.Fatal("expected a batch Editor started by tloop launch to match")
	}
	if process.Pid != 321 || process.projectPath != "/work/game" || !process.Batch {
		t.Fatalf("batch editor process mismatch: %#v", process)
	}
}

// Verifies a macOS GUI Editor started by tloop launch is listed without the Batch mark.
func TestMatchMacUnityProcessLeavesBatchUnsetForGuiEditor(t *testing.T) {
	process, matched := matchMacUnityProcess(
		322,
		[]string{macEditorForTest, "-projectPath", "/work/game", "-launchedByTloop"},
	)
	if !matched || process.Batch {
		t.Fatalf("GUI editor mismatch: matched=%v process=%#v", matched, process)
	}
}

// Verifies an asset import worker stays out of the Editor list even when it carries the tloop launch marker.
func TestMatchMacUnityProcessSkipsImportWorkerEvenWithTloopMarker(t *testing.T) {
	_, matched := matchMacUnityProcess(
		323,
		[]string{macEditorForTest, "-batchmode", "-projectPath", "/work/game", "-launchedByTloop", "-name", "AssetImportWorker0"},
	)
	if matched {
		t.Fatal("expected an import worker with the tloop marker to be skipped")
	}
}

// Verifies the original CLI's marker cannot make an unrelated batch process a tloop Editor.
func TestBatchEditorIgnoresUpstreamLaunchMarker(t *testing.T) {
	if !editorProcessFromArgs(1, []string{"Tuanjie", "-batchmode", "-launchedByUloop"}).ForeignBatch {
		t.Fatal("unexpected match for the upstream launch marker")
	}
}

// Verifies a Linux batch Editor started by tloop launch is listed with its project path and the Batch mark.
func TestMatchLinuxUnityProcessKeepsBatchEditorStartedByTloop(t *testing.T) {
	process, matched := matchLinuxUnityProcess(
		324,
		[]string{"/opt/Tuanjie/Editor/Tuanjie", "-batchmode", "-projectpath", "/work/game", "-launchedByTloop"},
	)
	if !matched {
		t.Fatal("expected a Linux batch Editor started by tloop launch to match")
	}
	if process.Pid != 324 || process.projectPath != "/work/game" || !process.Batch {
		t.Fatalf("linux batch editor process mismatch: %#v", process)
	}
}

// Verifies a Windows batch Editor started by tloop launch is listed with its project path and the Batch mark.
func TestParseWindowsUnityProcessesKeepsBatchEditorStartedByTloop(t *testing.T) {
	encode := func(commandLine string) string {
		return base64.StdEncoding.EncodeToString([]byte(commandLine))
	}
	output := "325|" + encode(`C:\Editor\Tuanjie.exe -batchmode -projectPath "C:\work\game" -launchedByTloop`) + "\r\n"

	processes := parseWindowsUnityProcesses(output)

	if len(processes) != 1 {
		t.Fatalf("process count mismatch: %#v", processes)
	}
	if processes[0].Pid != 325 || processes[0].projectPath != `C:\work\game` || !processes[0].Batch {
		t.Fatalf("windows batch editor process mismatch: %#v", processes[0])
	}
}

// Verifies a Linux Editor started with -nographics, in any letter case, is listed with the NoGraphics mark, and one
// started without it is not, so launch can tell a reused Editor cannot render.
func TestMatchLinuxUnityProcessMarksEditorWithoutGraphics(t *testing.T) {
	cases := []struct {
		name string
		arg  string
		want bool
	}{
		{name: "lower case", arg: "-nographics", want: true},
		{name: "mixed case", arg: "-noGraphics", want: true},
		{name: "other switch", arg: "-ignorecompilererrors", want: false},
	}
	for _, testCase := range cases {
		t.Run(testCase.name, func(t *testing.T) {
			process, matched := matchLinuxUnityProcess(
				325,
				[]string{"/opt/Tuanjie/Editor/Tuanjie", "-batchmode", testCase.arg, "-projectpath", "/work/game", "-launchedByTloop"},
			)
			if !matched {
				t.Fatal("expected a Linux batch Editor started by tloop launch to match")
			}
			if process.NoGraphics != testCase.want {
				t.Fatalf("NoGraphics = %v, want %v: %#v", process.NoGraphics, testCase.want, process)
			}
		})
	}
}
