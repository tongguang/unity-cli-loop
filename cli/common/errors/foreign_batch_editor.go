package clierrors

import "fmt"

// ForeignBatchEditorCloseAction says how to close a batch Unity tloop did not start, which tloop never does itself.
const ForeignBatchEditorCloseAction = "To close it, use the tool that started it."

// ForeignBatchEditorRunningText names the batch Unity that has the project open without tloop having started it.
func ForeignBatchEditorRunningText(pid int) string {
	return fmt.Sprintf("Unity is running for this project in batch mode, started by another tool (PID %d)", pid)
}

// ForeignBatchEditorWaitActions says what to do while such a Unity does not answer. Why no `tloop launch --restart` and
// no focus-window: launch refuses to stop it, and it has no window.
func ForeignBatchEditorWaitActions() []string {
	return []string{
		"If it is a build or a test run, wait until it ends; it may never start the tloop server.",
		"If it is an Editor that is starting, compiling, or reloading scripts, wait and retry.",
		ForeignBatchEditorCloseAction + " Then run `tloop launch`.",
	}
}
