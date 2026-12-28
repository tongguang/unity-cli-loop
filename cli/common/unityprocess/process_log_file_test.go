package unityprocess

import (
	"encoding/base64"
	"testing"
)

// Verifies the Editor log path is read from -logFile in both its spaced and "=" forms, case-insensitively,
// and that stdout ("-"), a missing value, or no flag give no path.
func TestLogFileFromArgs(t *testing.T) {
	for name, testCase := range map[string]struct {
		args []string
		want string
	}{
		"spaced":        {[]string{"Tuanjie", "-projectPath", "/p", "-logFile", "/logs/editor.log"}, "/logs/editor.log"},
		"equals":        {[]string{"Tuanjie", "-logfile=/logs/editor.log"}, "/logs/editor.log"},
		"upper case":    {[]string{"Tuanjie", "-LOGFILE", "/logs/editor.log"}, "/logs/editor.log"},
		"stdout":        {[]string{"Tuanjie", "-logFile", "-"}, ""},
		"missing value": {[]string{"Tuanjie", "-logFile"}, ""},
		"no flag":       {[]string{"Tuanjie", "-projectPath", "/p"}, ""},
	} {
		t.Run(name, func(t *testing.T) {
			if got := logFileFromArgs(testCase.args); got != testCase.want {
				t.Fatalf("logFileFromArgs = %q, want %q", got, testCase.want)
			}
		})
	}
}

// Verifies a Windows process list entry carries the -logFile path of its command line.
func TestParseWindowsUnityProcessesReadsTheLogFile(t *testing.T) {
	output := "4321|" + base64.StdEncoding.EncodeToString([]byte(`C:\Tuanjie\Tuanjie.exe -projectPath C:\p -logFile C:\logs\editor.log`)) + "\r\n"

	processes := parseWindowsUnityProcesses(output)

	if len(processes) != 1 || processes[0].LogFile != `C:\logs\editor.log` {
		t.Fatalf("processes = %#v", processes)
	}
}
