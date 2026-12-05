package host

import "github.com/pbnjay/memory"

// MemoryPressure reports low free physical memory or low commit headroom.
// QEMU commits guest RAM as the guest uses it, so a guest still growing
// toward its configured memory draws on the commit limit as well; shrinking
// the balloon returns both.
func MemoryPressure() bool {
	total := memory.TotalMemory()
	return total > 0 && memory.FreeMemory() < total/10 || windowsCommitLow()
}
