//go:build !windows

package dispatcher

import (
	"net"
	"os"
	"path/filepath"
)

func listenForLaunchStatus(address string) (net.Listener, error) {
	if err := os.MkdirAll(filepath.Dir(address), 0o700); err != nil {
		return nil, err
	}
	return net.Listen("unix", address)
}
