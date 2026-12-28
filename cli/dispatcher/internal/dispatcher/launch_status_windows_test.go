package dispatcher

import (
	"net"

	"github.com/Microsoft/go-winio"
)

func listenForLaunchStatus(address string) (net.Listener, error) {
	return winio.ListenPipe(address, nil)
}
