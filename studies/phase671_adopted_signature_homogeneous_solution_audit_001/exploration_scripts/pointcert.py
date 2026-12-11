"""exact pointwise Newton-Kantorovich certificate for a float solution of a reduced W-system (same inequalities as s11 with h = 0)."""
import math
from fractions import Fraction as Fr
import numpy as np
def certify_point(S, T, kap0):
    """S: wsys.WS ; T float vector ; kap0 Fraction.  returns (ok, rho_w, delta0, K2) all exact where relevant"""
    m = S.m
    J = S.J(T, float(kap0)); Y = np.linalg.inv(J)
    w = np.abs(T) + 1e-3 * np.abs(T).max(); w = w / w.max()
    Tt = [Fr(float(x)) for x in T]; wq = [Fr(float(x)) for x in w]
    r0 = S.Fx(Tt, kap0); J0 = S.Jx(Tt, kap0)
    Yq = [[Fr(int(round(Y[k][i] * 2 ** 44)), 2 ** 44) for i in range(m)] for k in range(m)]
    eta0 = max(abs(sum(Yq[k][i] * r0[i] for i in range(m))) / wq[k] for k in range(m))
    delta0 = max(sum(abs((1 if k == i else 0) - sum(Yq[k][j] * J0[j][i] for j in range(m))) * wq[i] for i in range(m)) / wq[k] for k in range(m))
    cols = {}
    for kk in range(m):
        for ab, v in S.Q[kk].items(): cols.setdefault(ab, []).append((kk, v))
    acc = [Fr(0)] * m
    for (a, b), lst in cols.items():
        ww = wq[a] * wq[b]
        for k in range(m):
            acc[k] += abs(sum(Yq[k][kk] * v for kk, v in lst)) * ww
    K2 = max(acc[k] / wq[k] for k in range(m))
    ok = delta0 < 1 and 4 * K2 * eta0 < (1 - delta0) ** 2
    return ok, (2 * eta0 / (1 - delta0) if delta0 < 1 else None), delta0, K2
