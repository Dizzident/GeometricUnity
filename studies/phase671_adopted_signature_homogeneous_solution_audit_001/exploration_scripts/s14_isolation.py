#!/usr/bin/env python3
"""x672: EXACT proof that selected certified W-solutions are isolated in the full 216-dimensional invariant space, i.e. the 216x216
Jacobian J(T*) is invertible at the true solution T*.   T* lies in the certified ball |T*-Tt|_w <= rho (s11 certificate, W coordinates).
J(T*) = J(Tt) + 2Q(., T*-Tt).  With Y ~ J(Tt)^-1 (dyadic), delta = |1 - Y J(Tt)|_inf (exact) and the crude exact bound
|Y 2Q(.,u)|_inf <= 2 |Y|_inf Qn |u|_inf,  Qn = max_k sum_{i,l} |Qsym_k,il|:   delta + 2 |Y|_inf Qn rho max(w) < 1  => J(T*) invertible.
usage: s14_isolation.py seg_kappa0 seg_Tnorm kappa"""
import sys, pickle, time
from fractions import Fraction as Fr
import numpy as np
segk, segn, kap = sys.argv[1], sys.argv[2], float(sys.argv[3])
argv0 = list(sys.argv); sys.argv = ['s11_cert.py', '1_2', segk, segn, '0', '0', 'none']
import s11_cert as C
import poly
t0 = time.time()
res = C.certify(kap, hint=1e-9)
assert res is not None and res[4] is not None
k0, h, rho, nT, dat = res
t = dat['t']; wi = dat['wi']
S = poly.Sys('1_2'); n = S.n
Tt = [Fr(0)] * n
for a, p in enumerate(C.S.piv): Tt[p] = Fr(int(t[a]), 2 ** C.PT)
# exact residual of the full system at Tt (sanity; tiny) and exact J(Tt)
r = S.Fx(Tt, k0)
J = [[S.M[k][i] for i in range(n)] for k in range(n)]
for k in range(n):
    J[k][k] += k0
    for (a, b), co in S.Qx[k].items():
        if Tt[b] != 0: J[k][a] += co * Tt[b]
        if Tt[a] != 0: J[k][b] += co * Tt[a]
Jf = np.array([[float(x) for x in row] for row in J])
Yf = np.linalg.inv(Jf)
# integer arithmetic: scale rows of J by LCD
import math
Jn = np.zeros((n, n), dtype=object); Ld = []
for k in range(n):
    l = 1
    for x in J[k]: l = l * x.denominator // math.gcd(l, x.denominator)
    Ld.append(l)
    for i in range(n): Jn[k, i] = int(J[k][i] * l)
PY = 160
y = np.array([[(int(round(Yf[k, i] * 2 ** 60)) << 100) // Ld[i] for i in range(n)] for k in range(n)], dtype=object)     # Y' = Y diag(1/L):  Y' (L J) ~ 1
YJ = y @ Jn
for k in range(n): YJ[k, k] -= 2 ** PY
delta = max(Fr(int(sum(abs(x) for x in YJ[k])), 2 ** PY) for k in range(n))
# |Y|_inf for Y = Y' diag(L)
Ynorm = max(Fr(int(sum(abs(int(y[k, i])) * Ld[i] for i in range(n))), 2 ** PY) for k in range(n))
Qn = max(sum(abs(v) for v in S.Qx[k].values()) for k in range(n))      # sum_{i<=l} |coef| >= sum_{i,l} |Qsym|
umax = rho * Fr(int(max(wi)), 2 ** C.PW)
tot = delta + 2 * Ynorm * Qn * umax
print('kappa = %s (%.6f), branch (%s, %s): |T~| = %.5f ; certified W-ball radius rho_w = %.3e ; max |exact residual at T~| = %.2e' % (k0, float(k0), segk, segn, nT, float(rho), max(abs(float(x)) for x in r)))
print('   exact: |1 - Y J(T~)|_inf = %.3e ; |Y|_inf = %.3e ; Qn = %.3e ; |T*-T~|_inf <= %.3e ; total = %.3e < 1 : %s  => 216x216 Jacobian invertible at the true solution: isolated in the full invariant space [certified]  (%.0fs)'
      % (float(delta), float(Ynorm), float(Qn), float(umax), float(tot), tot < 1, time.time() - t0)) if tot < 1 else print('   NOT certified: total', float(tot), 'delta', float(delta))
open('out_s14_isolation.txt', 'a').write('kappa=%s branch(%s,%s) rho=%.3e delta=%.3e total=%.3e invertible=%s\n' % (k0, segk, segn, float(rho), float(delta), float(tot), tot < 1))
