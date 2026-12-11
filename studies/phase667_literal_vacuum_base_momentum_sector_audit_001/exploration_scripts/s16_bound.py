#!/usr/bin/env python3
"""x668 S16 (FLOATING POINT illustration, labelled): outside the window (eps = -1, rho > rho**) the sector (k, b=0) has one
pair of REAL exponents +-s0 at xi -> 0. The solution that decays at xi -> 0 (Psi~ ~ om^{+s0}) is integrated outwards and
decomposed, at several om, into the local growing / decaying subspaces. A confined solution would have no growing part.
usage: s16_bound.py rho"""
import sys, math, io, contextlib, time
import numpy as np, scipy.linalg as sla
from scipy.integrate import solve_ivp
t0 = time.time()
rho_arg = sys.argv[1]
src = open('/tmp/claude-1000/s/072839315055/scratchpad/x668/s15_profile.py').read()
i = src.index("iA = 1j * A_")
sys.argv = ['s15', rho_arg, '1']
buf = io.StringIO()
with contextlib.redirect_stdout(buf):
    exec(compile(src[:i], 's15', 'exec'))
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x668 S16 FLOAT, sector (T, eps=-1, k, b=0), rho = %s : decaying-at-zero solution integrated outwards' % rho_arg)
ev0, V0 = sla.eig(R0)
real_pos = [j for j in range(len(ev0)) if abs(ev0[j].imag) < 1e-7 * abs(ev0[j]) and ev0[j].real > 0]
P('exponents at xi -> 0: %d oscillatory, real ones: %s' % (int((np.abs(ev0.real) < 1e-7 * np.abs(ev0)).sum()), np.array2string(np.sort(ev0[np.abs(ev0.imag) < 1e-7 * np.abs(ev0)].real), precision=5)))
for j in real_pos:
    s0 = ev0[j].real; y0 = V0[:, j]; y0 = y0 / np.linalg.norm(y0)
    oms = [1e-3, 1.0, math.sqrt(10.0), 10.0, math.sqrt(1000.0), 60.0]
    ts = [math.log(o) for o in oms]
    # segment-wise integration with an absolute tolerance tied to the current norm (components passing through zero)
    ys = [y0.astype(complex)]; nfev = 0; lognorm = [0.0]
    grid = np.linspace(ts[0], ts[-1], 221)
    cur = y0.astype(complex); curlog = 0.0; store = {0: (cur.copy(), 0.0)}
    targets = {int(np.argmin(np.abs(grid - t))): k_ for k_, t in enumerate(ts)}
    for gi in range(len(grid) - 1):
        nrm = np.linalg.norm(cur); cur = cur / nrm; curlog += math.log(nrm)
        seg = solve_ivp(rhs, (grid[gi], grid[gi + 1]), cur, method='DOP853', rtol=1e-8, atol=1e-10)
        cur = seg.y[:, -1]; nfev += seg.nfev
        if gi + 1 in targets: store[targets[gi + 1]] = (cur.copy(), curlog)
    class _S: pass
    sol = _S(); sol.y = np.array([store[k_][0] * 1.0 for k_ in range(len(ts))]).T; sol.logs = [store[k_][1] for k_ in range(len(ts))]
    P('real exponent s0 = %.5f : segment-wise integration done (%d rhs evaluations, %.0fs)' % (s0, nfev, time.time() - t0))
    P('     om        xi        |y|          share of the local GROWING subspace (coefficients in the eigenbasis of R(om))   #growing/#decaying/#oscillatory local exponents')
    for k_, om in enumerate(oms):
        y = sol.y[:, k_]
        ev, V = sla.eig(Rmat(om))
        cf = np.linalg.solve(V, y)
        tol = 1e-6 * np.abs(ev)
        gr = ev.real > tol; de = ev.real < -tol; os_ = ~gr & ~de
        nrm = np.linalg.norm(cf)
        P('   %7.3f %9.2f  %10.3e    growing %.4f   decaying %.4f   oscillatory %.4f      %d/%d/%d' % (om, om * om, np.linalg.norm(y) * math.exp(min(sol.logs[k_], 700.0)), np.linalg.norm(cf[gr]) / nrm, np.linalg.norm(cf[de]) / nrm, np.linalg.norm(cf[os_]) / nrm, int(gr.sum()), int(de.sum()), int(os_.sum())))
open('/tmp/claude-1000/s/072839315055/scratchpad/x668/out_s16_bound_rho%s.txt' % rho_arg.replace('/', 'o'), 'w').write('\n'.join(out) + '\n')
