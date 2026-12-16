"""[float] Asymptotic propagation speed along the shape legs (minimal series, large shape momentum), in units where the cone of G
has speed 1 (orthonormal V legs).  [hand] prediction: the component fixed by the secondary constraint moves on the cone of
Theta^{ab} = diag(theta_a), theta_j = G_j/2 - sum_{a != b, both != j} t_a t_b, i.e. speed |theta_f / theta_h| along fibre legs."""
import numpy as np, functools
from fractions import Fraction as F
from rs import Sys, leg_t
from v12_pencil import analyse
print = functools.partial(print, flush=True)
S = Sys(F(1, 4)); Gh, Gf = 5.25, 3.75; d = S.d
def theta(t):
    out = {}
    for cls, j in (('h', S.T), ('f', [a for a in range(d) if S.labels[a][0] == 'V'][0])):
        o = [t[a].real for a in range(d) if a != j]; s = sum(o); out[cls] = (Gh if cls == 'h' else Gf) / 2 - (s * s - sum(x * x for x in o))
    return out
for name, t in (("uniform c=0.3", leg_t(S, 'uniform', 0.3)), ("uniform c=0.15", leg_t(S, 'uniform', 0.15)), ("link tau=0.05", leg_t(S, 'link', 0.05, Gh, Gf)),
                ("link tau=0.033", leg_t(S, 'link', 0.033, Gh, Gf)), ("link tau=0.3", leg_t(S, 'link', 0.3, Gh, Gf))):
    th = theta(t); pred = abs(th['f'] / th['h'])
    for kk in ([300.0, 0, 0], [120.0, -200.0, 90.0]):
        kk = np.array(kk); o = analyse(S, t, kk, name, verbose=False); om = np.sort(abs(o['ev'].imag) / np.linalg.norm(kk))
        nfast = int((om > 1.02).sum())
        print(f"{name:16s} theta_h={th['h']:+.4f} theta_f={th['f']:+.4f} predicted speed {pred:.4f} | |k|={np.linalg.norm(kk):.0f}: max|omega|/|k| = {om[-1]:.4f}, "
              f"# exponents with |omega|/|k| > 1.02: {nfast}, off-axis {o['n_off']}, form {o['sig']}; bulk median {np.median(om):.4f}")
