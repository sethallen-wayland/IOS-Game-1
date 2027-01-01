#pragma once
// Linux stand-in for the one part of Grand Central Dispatch Fjell uses: dispatch_apply on a global queue.
#include <algorithm>
#include <atomic>
#include <cstddef>
#include <thread>
#include <vector>
#define QOS_CLASS_USER_INITIATED 0
#define QOS_CLASS_UTILITY 0
#define QOS_CLASS_BACKGROUND 0
#define QOS_CLASS_DEFAULT 0
typedef int dispatch_queue_t;
inline dispatch_queue_t dispatch_get_global_queue(long, unsigned long) { return 0; }
template <class F> void dispatch_apply(size_t n, dispatch_queue_t, F&& f) {
    unsigned k = std::max(1u, std::thread::hardware_concurrency());
    if (n <= 1 || k == 1) { for (size_t i = 0; i < n; i++) f(i); return; }
    std::atomic<size_t> next{0}; std::vector<std::thread> ts;
    auto work = [&] { for (size_t i; (i = next.fetch_add(1)) < n;) f(i); };
    for (unsigned t = 1; t < std::min<size_t>(k, n); t++) ts.emplace_back(work);
    work(); for (auto& t : ts) t.join();
}
