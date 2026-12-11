"""float: is the corank of J at kappa=0 a Noether-type identity  <[A,eps], E3A(F_A)> = 0 ?  Test: (a) at RANDOM A (not a solution): values of <[A,eps_i], E3A(F_A)> for the 32 invariant eps_i;
(b) left kernel of J(T, kappa=0) versus span{P [A,eps_i]}."""
import sys, pickle, numpy as np
from fractions import Fraction as Fr
exec(open('s12_struct.py').read().split("def stabiliser")[0].replace("tag = sys.argv[1] if len(sys.argv) > 1 else '1_2'", "tag = '1_2'"))
rng = np.random.default_rng(2)
res = []
def gauge_dirs(Tc):
    A = lower(Tc) + Bl
    return np.array([coords_of(np.array([comm(A[a], V3[k, 13].astype(float) * g[13]) for a in range(14)])) for k in eps_idx])
for trial in range(2):
    Tc = rng.normal(size=n) * 0.1 * (rng.random(n) < 0.3)
    Gd = gauge_dirs(Tc); E = S.F(Tc, 0.0)
    vals = Gd @ Pf @ E
    scale = np.abs(Gd).max() * np.abs(Pf @ E).max()
    P('random T (not a solution), trial %d: <[A,eps_i], E3A(F_A)> for the 32 eps_i: |.| < 1e-9*scale for %d of them; degrees of those eps: %s' % (trial, int((np.abs(vals) < 1e-9 * scale).sum()), [int(S.deg[eps_idx[i]]) for i in np.nonzero(np.abs(vals) < 1e-9 * scale)[0]]))
    J = S.J(Tc, 0.0); sv = np.linalg.svd(J, compute_uv=False)
    P('   corank of J(T, kappa=0) at this random T: %d' % int((sv < 1e-10 * sv[0]).sum()))
    u, s_, vt = np.linalg.svd(J); kd = int((s_ < 1e-10 * s_[0]).sum()); left = u[:, n - kd:]
    cand = (Gd @ Pf).T
    r = np.linalg.lstsq(cand, left, rcond=None); rs = np.linalg.norm(cand @ r[0] - left, axis=0)
    P('   left null vectors of J inside span{P[A,eps_i]}: %d of %d' % (int((rs < 1e-7).sum()), kd))
    right = vt[n - kd:]
    P('   right null vectors: Clifford degrees present:', sorted(set(int(S.deg[i]) for v in right for i in np.nonzero(np.abs(v) > 1e-8)[0])), ' legs:', sorted(set(int(S.leg[i]) for v in right for i in np.nonzero(np.abs(v) > 1e-8)[0])))
open('out_s17_noether.txt', 'w').write('\n'.join(out) + '\n')
