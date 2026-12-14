"""x680 certificates (adapted from x672/s11_cert.py; exact integer arithmetic, floating point only proposes data).
System F_kappa(T) = c + M T + Q(T,T) + kappa T on m unknowns (g680.QSys).
Interval certificate for centre line c(s) = Tt + s T1, s = kappa - kappa0 in [-h,h], approximate inverse Y, weights w:
   F_{kappa0+s}(c(s)+u) = r0 + s e1 + s^2 e2 + (J0 + s G1) u + Q(u,u),  e1 = J0 T1 + Tt, e2 = T1 + Q(T1,T1), G1 = 2Q(T1,.) + 1.
   eta_i = |Y e_i|_w, delta0 = |1 - Y J0|_w, gamma = |Y G1|_w, K2: |Y Q(u,u)|_w <= K2 |u|_w^2.
   A = eta0 + h eta1 + h^2 eta2, Bc = delta0 + h gamma.  If Bc < 1 and 4 K2 A < (1-Bc)^2 then for EVERY kappa in the interval
   g(u) = u - Y F(c(s)+u) maps the ball |u|_w <= rho into itself and contracts for every rho in [rho_s, R_u),
        rho_s = 2A/(1-Bc)  (small ball),   R_u = (1-Bc)/(2 K2)  (uniqueness radius, open ball).
   => exactly one zero in the open ball of radius R_u, it lies in the ball of radius rho_s, and Y and the Jacobian are invertible there
   (|1 - Y J(c+u)|_w <= Bc + 2 K2 |u|_w < 1 on the open ball R_u).
Junction: two certificates at a common kappa certify THE SAME zero if the small ball of one lies in the open uniqueness ball of the other.
"""
import math, time
from fractions import Fraction as Fr
import numpy as np

PT, P1, PY, PW, PK = 60, 44, 44, 30, 30


def lcm(a, b): return a * b // math.gcd(a, b)


def toint(x, p):
    return np.array([int(round(float(v) * 2 ** 20)) * 2 ** (p - 20) if abs(v) > 1e6 else int(round(float(v) * 2 ** p)) for v in np.ravel(x)], dtype=object).reshape(np.shape(x))


class Certifier:
    def __init__(self, S):
        self.S = S; m = self.m = S.m
        Lk = []
        for k in range(m):
            l = Fr(S.c[k]).denominator
            for x in S.M[k]: l = lcm(l, Fr(x).denominator)
            for v in S.Q[k].values(): l = lcm(l, Fr(v).denominator)
            Lk.append(l)
        cols = sorted(set(ab for k in range(m) for ab in S.Q[k]))
        self.cols = cols; cidx = {ab: i for i, ab in enumerate(cols)}; nc = len(cols)
        self.ca = np.array([a for a, b in cols]); self.cb = np.array([b for a, b in cols])
        Qm = np.zeros((m, nc), dtype=object)
        for k in range(m):
            for ab, v in S.Q[k].items(): Qm[k, cidx[ab]] = int(Fr(v) * Lk[k])
        self.Qm = Qm
        self.Mi = np.array([[int(Fr(S.M[k][i]) * Lk[k]) for i in range(m)] for k in range(m)], dtype=object)
        self.ci = np.array([int(Fr(S.c[k]) * Lk[k]) for k in range(m)], dtype=object)
        self.Ld = np.array(Lk, dtype=object); self.Lf = np.array([float(x) for x in Lk])

    def newton(self, T, kap, tol=1e-13):
        S = self.S
        for _ in range(40):
            r = S.F(T, kap)
            if np.abs(r).max() < tol * (1 + np.abs(T).max() ** 2 + abs(kap) * np.abs(T).max()): return T, True
            try: T = T - np.linalg.solve(S.J(T, kap), r)
            except Exception: return T, False
            if not np.isfinite(T).all() or np.abs(T).max() > 1e8: return T, False
        return T, np.abs(S.F(T, kap)).max() < 1e-9

    def fl_data(self, kap, Tguess):
        S = self.S; m = self.m
        T, ok = self.newton(np.array(Tguess, float), kap)
        if not ok: return None
        J = S.J(T, kap); Yo = np.linalg.inv(J); T1 = -Yo @ T
        best = None
        YQ = np.abs(np.einsum('kj,jil->kil', Yo, S.Qf))
        e2 = np.abs(Yo @ (T1 + np.einsum('kil,i,l->k', S.Qf, T1, T1)))
        G1 = np.abs(Yo @ (2 * np.einsum('kil,l->ki', S.Qf, T1) + np.eye(m)))
        for w in (np.abs(T) + 1e-3 * np.abs(T).max(), np.abs(T1) + 1e-3 * np.abs(T1).max(),
                  np.abs(T) + np.abs(T1) / np.abs(T1).max() * np.abs(T).max() + 1e-3 * np.abs(T).max(), e2 + 1e-3 * e2.max()):
            w = w / w.max()
            K2 = (np.einsum('kil,i,l->k', YQ, w, w) / w).max(); a2 = (e2 / w).max(); b1 = ((G1 @ w) / w).max()
            h = 1 / (b1 + 2 * np.sqrt(K2 * a2))
            if best is None or h > best[0]: best = (h, w)
        return T, T1, Yo / self.Lf[None, :], best[1], best[0]

    def certify(self, kap0f, Tguess, hint=None, point=False, wts=None):
        """returns dict or None.  point=True: h = 0 certificate at the dyadic kappa0 nearest to kap0f (or exactly kap0f if Fraction given)."""
        m = self.m; ca, cb, Qm, Mi, ci, Ld = self.ca, self.cb, self.Qm, self.Mi, self.ci, self.Ld
        d = self.fl_data(float(kap0f), Tguess)
        if d is None: return None
        T, T1, Y, w, hfl = d
        if wts is not None: w = np.array([float(x) for x in wts]); w = w / w.max()
        if isinstance(kap0f, Fr):
            assert (kap0f * 2 ** PK).denominator == 1; k0 = int(kap0f * 2 ** PK)
        else: k0 = int(round(kap0f * 2 ** PK))
        t = toint(T, PT); t1 = toint(T1, P1); y = toint(Y, PY); wi = toint(w, PW)
        wi = np.array([max(int(x), 1) for x in wi], dtype=object)
        tt = t[ca] * t[cb]
        r0 = ci * 2 ** (2 * PT + PK) + (Mi @ t) * 2 ** (PT + PK) + (Qm @ tt) * 2 ** PK + Ld * t * (k0 * 2 ** PT)
        J0 = Mi * 2 ** (PT + PK)
        G1 = np.zeros((m, m), dtype=object); QJ = np.zeros((m, m), dtype=object)
        for i_, (a, b) in enumerate(self.cols):
            col = Qm[:, i_]
            QJ[:, a] += col * t[b]; QJ[:, b] += col * t[a]
            G1[:, a] += col * t1[b]; G1[:, b] += col * t1[a]
        J0 = J0 + QJ * 2 ** PK
        for k in range(m): J0[k, k] += Ld[k] * k0 * 2 ** PT; G1[k, k] += Ld[k] * 2 ** P1
        e1 = J0 @ t1 + Ld * t * 2 ** (PK + P1)
        e2 = Ld * t1 * 2 ** P1 + Qm @ (t1[ca] * t1[cb])
        wn = lambda xn: max(Fr(abs(int(x)), int(w_)) for x, w_ in zip(xn, wi))
        eta0 = wn(y @ r0) * Fr(2 ** PW, 2 ** (PY + 2 * PT + PK))
        eta1 = wn(y @ e1) * Fr(2 ** PW, 2 ** (PY + PT + PK + P1))
        eta2 = wn(y @ e2) * Fr(2 ** PW, 2 ** (PY + 2 * P1))
        YJ = y @ J0; Dn = 2 ** (PY + PT + PK)
        for k in range(m): YJ[k, k] -= Dn
        delta0 = max(Fr(int(sum(abs(YJ[k, i]) * wi[i] for i in range(m))), int(wi[k]) * Dn) for k in range(m))
        YG = y @ G1
        gamma = max(Fr(int(sum(abs(YG[k, i]) * wi[i] for i in range(m))), int(wi[k]) * 2 ** (PY + P1)) for k in range(m))
        YQ = y @ Qm; ww = wi[ca] * wi[cb]
        K2 = max(Fr(int(np.dot(np.abs(YQ[k]), ww)), int(wi[k]) * 2 ** (PY + PW)) for k in range(m))
        if delta0 >= 1: return None
        base = dict(k0=Fr(k0, 2 ** PK), t=t, t1=t1, wi=wi, nT=float(np.linalg.norm(T)), Tf=T, detsign=float(np.sign(np.linalg.slogdet(self.S.J(T, float(kap0f)))[0])))
        if not point:
            hf = min(hfl, 0.9 * float(1 - delta0) / float(gamma)) if hint is None else hint
            for _ in range(60):
                h = Fr(int(hf * 2 ** 40), 2 ** 40)
                Bc = delta0 + h * gamma; A = eta0 + h * eta1 + h * h * eta2
                if h > 0 and Bc < 1 and 4 * K2 * A < (1 - Bc) ** 2:
                    base.update(h=h, rho=2 * A / (1 - Bc), Ru=(1 - Bc) / (2 * K2)); return base
                hf *= 0.8
            return None
        if 4 * K2 * eta0 < (1 - delta0) ** 2:
            base.update(h=Fr(0), rho=2 * eta0 / (1 - delta0), Ru=(1 - delta0) / (2 * K2), delta0=delta0, K2=K2); return base
        return None


def centre_at(cert, kap):
    """exact centre c(s) at kappa (Fractions), and weights (Fractions)"""
    s = Fr(kap) - cert['k0']
    return [Fr(int(a), 2 ** PT) + s * Fr(int(b), 2 ** P1) for a, b in zip(cert['t'], cert['t1'])], [Fr(int(x), 2 ** PW) for x in cert['wi']]


def same_zero(ca_, cb_, kap):
    """exact: small ball of ca_ at kappa inside the open uniqueness ball of cb_ at kappa"""
    xa, wa = centre_at(ca_, kap); xb, wb = centre_at(cb_, kap)
    return all(abs(a - b) + ca_['rho'] * wa_ < cb_['Ru'] * wb_ for a, b, wa_, wb_ in zip(xa, xb, wa, wb))


def chain(C, T0, ka, kb, log=None, maxiv=100000, hmin=1e-9):
    """certified continuation from kappa = ka to kb (either direction) starting at the float solution T0 (at ka).
    returns list of certificates (ordered along the run) and status string. Each certificate's Newton starts from the previous centre."""
    direction = 1 if kb > ka else -1
    end = Fr(ka).limit_denominator(2 ** 20); target = Fr(kb).limit_denominator(2 ** 20)
    T = np.array(T0, float); certs = []; fails = 0; t0 = time.time()
    d = C.fl_data(float(end), T); hprev = d[4] if d is not None else 1e-3
    status = 'ok'
    while (end - target) * direction < 0:
        k0f = float(end) + direction * 0.85 * hprev
        # predictor
        Tg = T
        if certs:
            c_ = certs[-1]; Tg = c_['Tf'] + (k0f - float(c_['k0'])) * np.array([float(Fr(int(b), 2 ** P1)) for b in c_['t1']])
        res = C.certify(k0f, Tg)
        good = res is not None and ((res['k0'] - res['h'] <= end) if direction > 0 else (res['k0'] + res['h'] >= end))
        if good and certs:
            # must be the same curve: junction check at the common point 'end' (directly, or through an exact point certificate at 'end'
            # whose tiny ball lies in the open uniqueness balls of both interval certificates), and no determinant sign change
            good = same_zero(certs[-1], res, end) or same_zero(res, certs[-1], end)
            if not good:
                c_ = certs[-1]
                # a dyadic kappa_j (denominator 2^PK) inside both intervals
                num = end * 2 ** PK
                kj = Fr(-((-num.numerator) // num.denominator), 2 ** PK) if direction < 0 else Fr(num.numerator // num.denominator, 2 ** PK)
                inside = abs(kj - c_['k0']) <= c_['h'] and abs(kj - res['k0']) <= res['h']
                if inside:
                    Tj = c_['Tf'] + (float(kj) - float(c_['k0'])) * np.array([float(Fr(int(b), 2 ** P1)) for b in c_['t1']])
                    pj = C.certify(kj, Tj, point=True)
                    good = pj is not None and same_zero(pj, c_, kj) and same_zero(pj, res, kj)
            if good and res['detsign'] != certs[-1]['detsign']: good = False
        if not good:
            hprev *= 0.5; fails += 1
            if hprev < hmin: status = 'STUCK at kappa = %.9f' % float(end); break
            continue
        certs.append(res); end = res['k0'] + direction * res['h']; hprev = float(res['h']) * 1.25; T = res['Tf']
        if log and len(certs) % 25 == 0: log('   %d intervals, covered to kappa = %.6f, h = %.2e, |T| = %.5f, rho = %.1e, retries %d, %.0fs' % (len(certs), float(end), float(res['h']), res['nT'], float(res['rho']), fails, time.time() - t0))
        if len(certs) >= maxiv: status = 'maxiv'; break
    return certs, status, end
