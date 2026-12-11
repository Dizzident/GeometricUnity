#!/usr/bin/env python3
"""x672: CERTIFIED continuation of a solution branch of the W-system (55 unknowns) over a kappa-interval, exact integer arithmetic.
For a centre (kappa0, Tt, T1) and approximate inverse Y (all dyadic rationals, obtained in floating point), and s in [-h,h]:
   c(s) = Tt + s T1,   Ups_{kappa0+s}(c(s)+u) = r0 + s e1 + s^2 e2 + (J0 + s G1) u + Q(u,u)
   e1 = J0 T1 + Tt, e2 = T1 + Q(T1,T1), G1 = 2Q(T1,.) + 1.
With the weighted max norm |u|_w = max |u_k|/w_k:  eta_i = |Y e_i|_w, delta0 = |1 - Y J0|_w, gamma = |Y G1|_w,
   K2 = max_k (1/w_k) sum_{a<=b} |(Y Q)_{k,ab}| w_a w_b   (so |Y Q(u,u)|_w <= K2 |u|_w^2).
If  Bc = delta0 + h gamma < 1  and  4 K2 (eta0 + h eta1 + h^2 eta2) < (1-Bc)^2   then for EVERY kappa in [kappa0-h, kappa0+h] the map
u -> u - Y Ups(c(s)+u) is a contraction of the ball |u|_w <= rho = 2A/(1-Bc) into itself: exactly one zero there (Banach).
All these quantities are computed exactly (Python integers / Fractions); floating point only proposes kappa0, Tt, T1, Y, w, h.
(Equations are pre-multiplied by positive integers L_k to clear denominators; this is absorbed in Y.)
usage: s11_cert.py tag seg_kappa0 seg_Tnorm ka kb outname
"""
import sys, pickle, time, math
from fractions import Fraction as Fr
import numpy as np
import wsys
tag = sys.argv[1]; segk = float(sys.argv[2]); segn = float(sys.argv[3]); ka = float(sys.argv[4]); kb = float(sys.argv[5]); outname = sys.argv[6]
S = wsys.WS(tag); m = S.m
segs = pickle.load(open('segments_%s.pkl' % tag, 'rb'))
path = None
for (lo, hi, p) in segs:
    j = int(np.argmin([abs(k_ - segk) for k_, _ in p]))
    if abs(p[j][0] - segk) < 0.05 * (1 + abs(segk)) and abs(np.linalg.norm(p[j][1]) - segn) < 2e-3 * (1 + segn): path = p; break
assert path is not None, 'segment not found'
pk = np.array([k_ for k_, _ in path])
# integer system
def lcm(a, b): return a * b // math.gcd(a, b)
Lk = []
for k in range(m):
    l = S.c[k].denominator
    for x in S.M[k]: l = lcm(l, x.denominator)
    for v in S.Q[k].values(): l = lcm(l, v.denominator)
    Lk.append(l)
cols = sorted(set(ab for k in range(m) for ab in S.Q[k]))
cidx = {ab: i for i, ab in enumerate(cols)}; nc = len(cols)
ca = np.array([a for a, b in cols]); cb = np.array([b for a, b in cols])
Qm = np.zeros((m, nc), dtype=object)
for k in range(m):
    for ab, v in S.Q[k].items(): Qm[k, cidx[ab]] = int(v * Lk[k])
Mi = np.array([[int(S.M[k][i] * Lk[k]) for i in range(m)] for k in range(m)], dtype=object)
ci = np.array([int(S.c[k] * Lk[k]) for k in range(m)], dtype=object)
Ld = np.array(Lk, dtype=object)
Lf = np.array(Lk, float)
PT, P1, PY, PW, PK = 60, 44, 44, 30, 30
def toint(x, p): return np.array([int(round(float(v) * 2 ** 20)) * 2 ** (p - 20) if abs(v) > 1e6 else int(round(float(v) * 2 ** p)) for v in np.ravel(x)], dtype=object).reshape(np.shape(x))
def newton(T, kap):
    for _ in range(30):
        r = S.F(T, kap)
        if np.abs(r).max() < 1e-13 * (1 + np.abs(T).max() ** 2 + abs(kap) * np.abs(T).max()): return T, True
        T = T - np.linalg.solve(S.J(T, kap), r)
        if not np.isfinite(T).all(): return T, False
    return T, np.abs(S.F(T, kap)).max() < 1e-9
def fl_data(kap):
    j = int(np.argmin(np.abs(pk - kap)))
    T, ok = newton(path[j][1].copy(), kap)
    if not ok or np.abs(T - path[j][1]).max() > 0.5 * (np.abs(path[j][1]).max()) : return None
    J = S.J(T, kap); Yo = np.linalg.inv(J); T1 = -Yo @ T
    best = None
    YQ = np.abs(np.einsum('kj,jil->kil', Yo, S.Qf))
    e2 = np.abs(Yo @ (T1 + np.einsum('kil,i,l->k', S.Qf, T1, T1)))
    G1 = np.abs(Yo @ (2 * np.einsum('kil,l->ki', S.Qf, T1) + np.eye(m)))
    for w in (np.abs(T) + 1e-3 * np.abs(T).max(), np.abs(T1) + 1e-3 * np.abs(T1).max(), np.abs(T) + np.abs(T1) / np.abs(T1).max() * np.abs(T).max() + 1e-3 * np.abs(T).max(),
              e2 + 1e-3 * e2.max()):
        w = w / w.max()
        K2 = (np.einsum('kil,i,l->k', YQ, w, w) / w).max(); a2 = (e2 / w).max(); b1 = ((G1 @ w) / w).max()
        h = 1 / (b1 + 2 * np.sqrt(K2 * a2))
        if best is None or h > best[0]: best = (h, w)
    return T, T1, Yo / Lf[None, :], best[1], best[0]
def wnorm_vec(xn, wi):      # integer vector numerators, returns max |x_k| / w_k as Fraction (denominators handled by caller)
    return max(Fr(abs(int(x)), int(w_)) for x, w_ in zip(xn, wi))
def certify(kap0f, hint=None):
    d = fl_data(kap0f)
    if d is None: return None
    T, T1, Y, w, hfl = d
    k0 = int(round(kap0f * 2 ** PK))
    t = toint(T, PT); t1 = toint(T1, P1); y = toint(Y, PY); wi = toint(w, PW)
    wi = np.array([max(int(x), 1) for x in wi], dtype=object)
    # r0 numerator over 2^(2PT+PK)
    tt = t[ca] * t[cb]
    r0 = ci * 2 ** (2 * PT + PK) + (Mi @ t) * 2 ** (PT + PK) + (Qm @ tt) * 2 ** PK + Ld * t * (k0 * 2 ** PT)
    # J0 numerator over 2^(PT+PK)
    J0 = Mi * 2 ** (PT + PK)
    G1 = np.zeros((m, m), dtype=object)
    QJ = np.zeros((m, m), dtype=object)
    for i_, (a, b) in enumerate(cols):
        col = Qm[:, i_]
        QJ[:, a] += col * t[b]; QJ[:, b] += col * t[a]
        G1[:, a] += col * t1[b]; G1[:, b] += col * t1[a]
    J0 = J0 + QJ * 2 ** PK
    for k in range(m): J0[k, k] += Ld[k] * k0 * 2 ** PT; G1[k, k] += Ld[k] * 2 ** P1          # G1 over 2^P1
    # e1 = J0 T1 + L*Tt : J0 t1 over 2^(PT+PK+P1) ; L t over 2^PT
    e1 = J0 @ t1 + Ld * t * 2 ** (PK + P1)                                    # over 2^(PT+PK+P1)
    e2 = Ld * t1 * 2 ** P1 + Qm @ (t1[ca] * t1[cb])                           # over 2^(2 P1)
    eta0 = wnorm_vec(y @ r0, wi) * Fr(2 ** PW, 2 ** (PY + 2 * PT + PK))
    eta1 = wnorm_vec(y @ e1, wi) * Fr(2 ** PW, 2 ** (PY + PT + PK + P1))
    eta2 = wnorm_vec(y @ e2, wi) * Fr(2 ** PW, 2 ** (PY + 2 * P1))
    YJ = y @ J0                                                               # over 2^(PY+PT+PK)
    D = 2 ** (PY + PT + PK)
    for k in range(m): YJ[k, k] -= D
    delta0 = max(Fr(int(sum(abs(YJ[k, i]) * wi[i] for i in range(m))), int(wi[k]) * D) for k in range(m))
    YG = y @ G1
    gamma = max(Fr(int(sum(abs(YG[k, i]) * wi[i] for i in range(m))), int(wi[k]) * 2 ** (PY + P1)) for k in range(m))
    YQ = y @ Qm                                                               # over 2^PY
    ww = wi[ca] * wi[cb]
    K2 = max(Fr(int(np.dot(np.abs(YQ[k]), ww)), int(wi[k]) * 2 ** (PY + PW)) for k in range(m))
    if delta0 >= 1: return None
    # choose h
    hf = min(hfl, 0.9 * float(1 - delta0) / float(gamma)) if hint is None else hint
    for _ in range(60):
        h = Fr(int(hf * 2 ** 40), 2 ** 40)
        Bc = delta0 + h * gamma; A = eta0 + h * eta1 + h * h * eta2
        if h > 0 and Bc < 1 and 4 * K2 * A < (1 - Bc) ** 2:
            return Fr(k0, 2 ** PK), h, 2 * A / (1 - Bc), float(np.linalg.norm(T)), dict(t=t, wi=wi, eta0=float(eta0), eta1=float(eta1), eta2=float(eta2), delta0=float(delta0), gamma=float(gamma), K2=float(K2))
        hf *= 0.8
    # pointwise (h = 0)?
    if 4 * K2 * eta0 < (1 - delta0) ** 2: return Fr(k0, 2 ** PK), Fr(0), 2 * eta0 / (1 - delta0), float(np.linalg.norm(T)), None
    return None
if __name__ == '__main__':
    t0 = time.time(); ivs = []; end = Fr(ka).limit_denominator(2 ** 20); target = Fr(kb).limit_denominator(2 ** 20)
    d = fl_data(ka); hprev = d[4] if d is not None else 1e-3
    fails = 0; log = open(outname + '.log', 'w')
    while end < target:
        k0f = float(end) + 0.85 * hprev
        res = certify(k0f)
        if res is None or res[1] == 0 or res[0] - res[1] > end:
            hprev *= 0.5; fails += 1
            if hprev < 1e-9: print('STUCK at', float(end), file=log, flush=True); break
            continue
        k0, h, rho, nT, dat = res
        ivs.append((k0 - h, k0 + h, k0, rho, nT)); end = k0 + h; hprev = float(h) * 1.25
        if len(ivs) % 20 == 0: print('%d intervals, covered up to kappa = %.6f, h = %.3e, |T| = %.4f, rho_w = %.2e, retries %d, %.0fs' % (len(ivs), float(end), float(h), nT, float(rho), fails, time.time() - t0), file=log, flush=True)
    # exact coverage check
    ok = ivs and ivs[0][0] <= Fr(ka).limit_denominator(2 ** 20) and all(ivs[i + 1][0] <= ivs[i][1] for i in range(len(ivs) - 1))
    print('DONE: %d intervals; certified cover of [%s, %s] ~ [%.6f, %.6f]; contiguous (exact check): %s; min h %.2e; %.0fs' % (len(ivs), ivs[0][0], ivs[-1][1], float(ivs[0][0]), float(ivs[-1][1]), ok, min(float(i[1] - i[0]) / 2 for i in ivs), time.time() - t0), file=log, flush=True)
    pickle.dump(ivs, open(outname + '.pkl', 'wb'))
