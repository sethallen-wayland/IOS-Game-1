#pragma once
// Included before every file in the Linux build (-include). It gives the few Apple C calls and the headers that
// Apple's library happens to bring in on its own, so the engine's own files need no Linux cases of their own.
#include <cstdint>
#include <cstring>
#include <ctime>
#define CLOCK_UPTIME_RAW CLOCK_MONOTONIC
static inline uint64_t clock_gettime_nsec_np(clockid_t c) { timespec t; clock_gettime(c, &t); return uint64_t(t.tv_sec) * 1000000000ull + uint64_t(t.tv_nsec); }
