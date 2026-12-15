# validation of the fermionic operator: Clifford, covariance of the symbol, frozen shells (flat and curved leg values)
import numpy as np, sys, time
from lib import *
np.set_printoptions(linewidth=200, precision=6, suppress=True)
rng = np.random.default_rng(1)
def shells(F, t, axis, epsC=1, chiral=0):
    S0 = F.symbol(axis); M = F.link(t, epsC, chiral)
    ev = np.linalg.eigvals(-np.linalg.solve(S0, M))
    z = F.cs*F.eta[axis]*ev**2   # cs * P.P at a root of det(p S + M); phase673: det_S(Pslash+mu) = (mu^2 - cs P.P)^64
    zr = np.round(z, 5)
    vals, cnt = np.unique(zr, return_counts=True)
    o = np.argsort(-cnt)
    return [(vals[i], int(cnt[i])) for i in o[:6]]
for eta4, sL, cs, name in [((1,-1,-1,-1), 1, 1, "(7,7) cs=+1"), ((1,-1,-1,-1), 1, -1, "(7,7) cs=-1"), ((1,1,1,1), 1, 1, "(13,1) cs=+1")]:
    t0 = time.time()
    g = Geo(eta4, sL); F = Ferm(g, cs)
    for a in range(14):
        for b in range(14):
            ac = F.gam[a]@F.gam[b] + F.gam[b]@F.gam[a]
            assert np.allclose(ac, 2*cs*g.eta[a]*(a==b)*np.eye(128))
    assert np.allclose(F.Omhat@F.Omhat, np.eye(128))
    # random so(p,q) generator z^c_d (eta z antisymmetric), covariance of the symbol
    Am = rng.standard_normal((14,14)); Am = Am - Am.T
    z = np.diag(g.eta) @ Am          # z^c_d = eta_c A_cd
    Sz = F.spin(z)
    err = max(np.abs(Sz@F.gam[e] - F.gam[e]@Sz - sum(z[c,e]*F.gam[c] for c in range(14))).max() for e in range(14))
    P = rng.standard_normal(14)
    sig = sum(P[a]*F.symbol(a) for a in range(14))
    rz = F.rhoV(z)
    P2 = -P @ z                       # covector transforms dually
    sig2 = sum(P2[a]*F.symbol(a) for a in range(14))
    err2 = np.abs(rz@sig - sig@rz - sig2).max()
    err2b = np.abs(rz@sig - sig@rz + sig2).max()
    PP = (g.eta*P*P).sum()
    sgn, ld = np.linalg.slogdet(sig)
    print(name, f" spin covariance {err:.1e}; symbol covariance {err2:.1e} (other sign {err2b:.1e}); log|det sigma| - (64 log144 + 960 log|P.P|) = {ld - 64*np.log(144) - 960*np.log(abs(PP)):.2e}")
    # frozen shells
    for u in [0.0, 0.3, 0.75, 0.875]:
        GH, Gtr, G9 = leg_values(u)
        t = tvec(4*GH, 4*Gtr, 4*G9)       # units m = n_E/(4 kappa)
        s = t.sum()
        print(f"   u={u}: mu_H={s-2*t[0]}, mu_tr={s-2*t[13]}, mu_9={s-2*t[4]} ; cs*P.P roots (value, mult):", shells(F, t, 0)[:4])
    print("   chiral member u=0, axis 0:", shells(F, tvec(21,21,15), 0, chiral=1)[:3], " expect -+4*3789 =", 4*3789)
    print("   time", time.time()-t0)
