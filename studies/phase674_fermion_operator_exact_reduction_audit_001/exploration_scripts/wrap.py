import sys, runpy, resource, atexit
def _r(): sys.stderr.write('PEAK_RSS_MB %.0f %s\n' % (resource.getrusage(resource.RUSAGE_SELF).ru_maxrss / 1024, ' '.join(sys.argv)))
atexit.register(_r)
sys.argv = sys.argv[1:]
runpy.run_path(sys.argv[0], run_name='__main__')
