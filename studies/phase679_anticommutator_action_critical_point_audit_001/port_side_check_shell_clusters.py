# side check (floating point, outside the program): cluster the exploration's stored float shell values at kappa = 20
import pickle, numpy as np
d = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x680/frozen_20.pkl','rb'))
for name, r in d.items():
    sh = r['shells']; u = r['u']
    if u == 0 or len(sh) == 0: continue
    real = np.abs(sh[:,1]) < 1e-6*max(1.0, np.abs(sh[:,0]).max())
    if real.sum() == 0:
        # purely imaginary s: use s^2 = -(imag)^2
        v = -(sh[:,1]**2) * u / 400.0
    else:
        v = sh[real,0]**2 * u / 400.0
    v = np.sort(v)
    out = []
    for tol in (1e-4, 1e-5, 1e-6, 1e-7, 1e-8, 1e-9, 1e-10, 1e-11):
        gaps = np.diff(v) > tol*np.abs(v[1:])
        out.append((tol, int(gaps.sum())+1))
    print(name, 'u', u, 'n', len(v), 'clusters by relative gap tolerance:', out)

# second part: the exploration's stored values for r = 1/2 (kappa = 100) and r = 2 (kappa = 400)
for fn, kap in (('frozenr_100_r1_2.pkl', 100.0), ('frozenr_400_r2.pkl', 400.0)):
    d = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x680/'+fn,'rb'))
    for name, r in d.items():
        if not isinstance(r, dict) or 'shells' not in r: print(fn, name, type(r)); continue
        sh = np.asarray(r['shells']); u = r['u']
        if u == 0 or len(sh) == 0: continue
        real = np.abs(sh[:,1]) < 1e-6*max(1.0, np.abs(sh[:,0]).max())
        v = (sh[real,0]**2 if real.sum() else -(sh[:,1]**2)) * u / kap**2
        v = np.sort(v); out = []
        for tol in (1e-5, 1e-6, 1e-7, 1e-8, 1e-9, 1e-10):
            out.append((tol, int((np.diff(v) > tol*np.abs(v[1:])).sum())+1))
        print(fn, name, 'u', u, 'n', len(v), 'real', int(real.sum()), 'range', float(v.min()), float(v.max()), out)
