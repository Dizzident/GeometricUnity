import sys, runpy, resource, time
t = time.time(); sys.argv = sys.argv[1:]
try:
    runpy.run_path(sys.argv[0], run_name='__main__')
finally:
    r = resource.getrusage(resource.RUSAGE_SELF)
    print('[runner] wall %.0fs, cpu %.0fs (cpu/wall = %.2f cores), peak RSS %.2f GiB' % (time.time() - t, r.ru_utime + r.ru_stime, (r.ru_utime + r.ru_stime) / max(1e-9, time.time() - t), r.ru_maxrss / 1048576.0))
