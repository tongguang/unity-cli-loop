package projectrunner

// heldCompileStatusMessage words the Compiling state for a compile Unity holds until Play Mode ends;
// the default message promises a domain reload that does not come until then.
const heldCompileStatusMessage = "Tuanjie will compile scripts when Play Mode ends. Script Changes While Playing is set to Recompile After Finished Playing."

// heldCompileStatusNextActions replaces "run tloop status again", which would repeat the same answer
// until Play Mode ends.
var heldCompileStatusNextActions = []string{
	"Run `tloop control-play-mode --action Stop` to leave Play Mode and start compilation and domain reload.",
	"Run tloop status again after that.",
}

// applyHeldCompileGuidance prints IsCompileHeldUntilPlayModeEnds only while it is true, and rewords a
// Compiling report whose compile Unity holds until Play Mode ends.
func applyHeldCompileGuidance(report *statusReport, state string, response editorStatusResponse) {
	if !response.HasEditorState || !response.IsCompileHeldUntilPlayModeEnds {
		return
	}
	report.IsCompileHeldUntilPlayModeEnds = &response.IsCompileHeldUntilPlayModeEnds
	if state != statusStateCompiling {
		return
	}
	report.Message = heldCompileStatusMessage
	report.NextActions = append([]string(nil), heldCompileStatusNextActions...)
}
