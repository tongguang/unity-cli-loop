package dispatcher

import (
	"context"
	"os"
	"runtime"
	"time"

	"github.com/hatayama/unity-cli-loop/common/clicore"
	"github.com/hatayama/unity-cli-loop/common/unityprocess"
	"github.com/hatayama/unity-cli-loop/common/unityprocess/unitydialog"
)

type launchDeps struct {
	now                     func() time.Time
	findRunningUnityProcess func(context.Context, string) (*unityprocess.UnityProcess, error)
	// Quit must not report success while an unidentified Editor may still own this project.
	findRunningUnityProcessDefinitively func(context.Context, string) (*unityprocess.UnityProcess, error)
	focusUnityProcess                   func(context.Context, int) error
	killUnityProcess                    func(int) error
	requestUnityQuit                    func(context.Context, string) bool
	resolveUnityExecutablePath          func(string) (string, error)
	waitForUnityProcessExit             func(context.Context, string, int, time.Duration, time.Duration) error
	waitForUnityStartupMarker           func(context.Context, string, time.Duration, time.Duration) error
	waitForToolReadiness                func(context.Context, string, time.Duration, clicore.DialogFinder, clicore.DialogLookSchedule) error
	// lookForDialogs reads the modal dialogs of the Editor that lookupProcess finds, through the
	// operating system.
	lookForDialogs func(context.Context, string, unitydialog.ProcessLookup) ([]unitydialog.Dialog, error)
	// answerDialog reads the modal dialogs of the Editor lookupProcess finds and, in the same look,
	// presses answer's label in the frontmost one when it is the dialog answer names.
	answerDialog func(
		ctx context.Context, projectRoot string, lookupProcess unitydialog.ProcessLookup, answer unitydialog.DialogAnswer,
	) (unitydialog.AnswerResult, error)
	// canPressDialogs is whether tloop press-dialog-button works on this operating system.
	canPressDialogs         bool
	probeProjectIpcFallback func(context.Context, string) error
	removePath              func(string) error
	statPath                func(string) (os.FileInfo, error)
	isUnityLockfileHeld     func(string) (bool, error)
	sleep                   func(time.Duration)
	lacksXDisplay           func() bool
}

func defaultLaunchDeps() launchDeps {
	return launchDeps{
		now:                                 time.Now,
		findRunningUnityProcess:             unityprocess.FindRunningUnityProcess,
		findRunningUnityProcessDefinitively: unityprocess.FindRunningUnityProcessDefinitively,
		focusUnityProcess:                   unityprocess.FocusUnityProcess,
		killUnityProcess:                    killUnityProcess,
		requestUnityQuit:                    requestUnityQuit,
		resolveUnityExecutablePath:          resolveUnityExecutablePath,
		waitForUnityProcessExit:             waitForUnityProcessExit,
		waitForUnityStartupMarker:           waitForUnityStartupMarkerOrTimeout,

		lookForDialogs:          lookForLaunchDialogs,
		answerDialog:            answerLaunchDialog,
		canPressDialogs:         unitydialog.NewInspector(runtime.GOOS, nil).CanPress(),
		waitForToolReadiness:    clicore.WaitForToolReadinessWithTimeout,
		probeProjectIpcFallback: clicore.ProbeToolReadinessSequence,
		removePath:              os.RemoveAll,
		statPath:                os.Stat,
		isUnityLockfileHeld:     isUnityLockfileHeld,
		sleep:                   time.Sleep,
		lacksXDisplay: func() bool {
			return launchLacksXDisplay(runtime.GOOS, os.Getenv("DISPLAY"))
		},
	}
}

// lookForLaunchDialogs reads the dialogs of the Editor lookupProcess finds, on this operating system.
func lookForLaunchDialogs(
	ctx context.Context,
	projectRoot string,
	lookupProcess unitydialog.ProcessLookup,
) ([]unitydialog.Dialog, error) {
	return unitydialog.NewInspector(runtime.GOOS, lookupProcess).Inspect(ctx, projectRoot)
}

// answerLaunchDialog reads the dialogs of the Editor lookupProcess finds and gives answer to the
// frontmost one when it is the dialog answer names, on this operating system.
func answerLaunchDialog(
	ctx context.Context,
	projectRoot string,
	lookupProcess unitydialog.ProcessLookup,
	answer unitydialog.DialogAnswer,
) (unitydialog.AnswerResult, error) {
	return unitydialog.NewInspector(runtime.GOOS, lookupProcess).InspectAndAnswer(ctx, projectRoot, answer)
}
