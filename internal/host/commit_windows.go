package host

import (
	"unsafe"

	"golang.org/x/sys/windows"
)

var getPerformanceInfo = windows.NewLazySystemDLL("kernel32.dll").NewProc("K32GetPerformanceInfo")

// performanceInformation is PERFORMANCE_INFORMATION from psapi.h. The
// commit and physical counters are in pages of PageSize bytes.
type performanceInformation struct {
	cb                uint32
	CommitTotal       uintptr
	CommitLimit       uintptr
	CommitPeak        uintptr
	PhysicalTotal     uintptr
	PhysicalAvailable uintptr
	SystemCache       uintptr
	KernelTotal       uintptr
	KernelPaged       uintptr
	KernelNonpaged    uintptr
	PageSize          uintptr
	HandleCount       uint32
	ProcessCount      uint32
	ThreadCount       uint32
}

// readPerformanceInfo reads the system commit and memory counters; it
// changes nothing.
func readPerformanceInfo() (performanceInformation, bool) {
	var info performanceInformation
	if getPerformanceInfo.Find() != nil {
		return info, false
	}
	info.cb = uint32(unsafe.Sizeof(info))
	r, _, _ := getPerformanceInfo.Call(uintptr(unsafe.Pointer(&info)), uintptr(info.cb))
	return info, r != 0
}

func windowsCommitAvailable() (uint64, bool) {
	info, ok := readPerformanceInfo()
	if !ok {
		return 0, false
	}
	return commitHeadroom(uint64(info.CommitLimit), uint64(info.CommitTotal), uint64(info.PageSize))
}

func windowsCommitLow() bool {
	info, ok := readPerformanceInfo()
	return ok && commitLow(uint64(info.CommitLimit), uint64(info.CommitTotal), uint64(info.PageSize))
}
