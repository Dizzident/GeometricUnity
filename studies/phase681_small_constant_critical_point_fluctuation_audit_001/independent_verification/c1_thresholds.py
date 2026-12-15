#!/usr/bin/env python3
"""VERIFIER 681 item 3: zero-displacement thresholds on the dilation blocks, EXACT.
m_r(lam) = det(lam P_b + R_b), R_b = block of the symmetric part of P D_r (K0 at T = 0 is kappa P + R).
Own method: exact integer determinants (Bareiss) at n+1 integer nodes, exact Newton interpolation, sympy for factorisation/Sturm counts.
INHERITED: tables P, D, A_I, labels of member pickles (phase679 exploration); member r = 3 built with g680.build_member (not written to disk there).
usage: c1_thresholds.py"""
import sys, pickle, math, time
sys.dont_write_bytecode = True
from fractions import Fraction as Fr
import sympy as sy
import lib681
t0 = time.time()
lam = sy.symbols('lam')
def bareiss_det(M):
    n = len(M); A = [r[:] for r in M]; prev = 1; sign = 1
    for k in range(n - 1):
        if A[k][k] == 0:
            p = next((i for i in range(k + 1, n) if A[i][k] != 0), None)
            if p is None: return 0
            A[k], A[p] = A[p], A[k]; sign = -sign
        for i in range(k + 1, n):
            for j in range(k + 1, n):
                A[i][j] = (A[i][j] * A[k][k] - A[i][k] * A[k][j]) // prev
        prev = A[k][k]
    return sign * A[n - 1][n - 1]
def detpoly(Pb, Rb):
    """exact coefficients (low to high) of det(lam Pb + Rb), integer matrices"""
    n = len(Pb); xs = list(range(-(n // 2), n - n // 2 + 1)); ys = [bareiss_det([[x * Pb[i][j] + Rb[i][j] for j in range(n)] for i in range(n)]) for x in xs]
    # Newton divided differences
    dd = [Fr(y) for y in ys]; co = [dd[0]]
    for k in range(1, len(xs)):
        dd = [(dd[i + 1] - dd[i]) / (xs[i + k] - xs[i]) for i in range(len(dd) - 1)]; co.append(dd[0])
    poly = sy.Poly(0, lam, domain='QQ'); basis = sy.Poly(1, lam, domain='QQ')
    for k in range(len(xs)):
        poly = poly + basis * sy.Rational(co[k].numerator, co[k].denominator); basis = basis * sy.Poly(lam - xs[k], lam, domain='QQ')
    return poly
def member(tag, r):
    try: return lib681.Member(tag)
    except FileNotFoundError:
        sys.path.insert(0, '/home/josh/Documents/GitHub/GeometricUnity/studies/phase679_anticommutator_action_critical_point_audit_001/exploration_scripts')
        import g680
        return lib681.Member(mb=g680.build_member(Fr(r), lambda *a: None))
res = {}
for tag, r in (('0_1', 0), ('1_2', Fr(1, 2)), ('2_1', 2), ('3_1', 3)):
    try: M = member(tag, r)
    except Exception as e:
        print('member r = %s: could not be built here (%s: %s) -> NOT DONE' % (r, type(e).__name__, e)); continue
    n = M.n; PD = lib681.matmul(M.P, M.D)
    R = [[(PD[i][j] + PD[j][i]) / 2 for j in range(n)] for i in range(n)]
    for b in (1, 0, 2, 3):
        ix = [i for i in range(n) if M.blk[i] == b]
        L = 1
        for i in ix:
            for j in ix:
                for x in (R[i][j], M.P[i][j]): L = L * Fr(x).denominator // math.gcd(L, Fr(x).denominator)
        Pb = [[int(M.P[i][j] * L) for j in ix] for i in ix]; Rb = [[int(R[i][j] * L) for j in ix] for i in ix]
        p = detpoly(Pb, Rb); assert p.degree() == len(ix)
        p = p.monic(); res[(tag, b)] = p
        sqf = sy.Poly(sy.quo(p, sy.gcd(p, p.diff(lam))), lam, domain='QQ')
        nreal = sqf.count_roots(); 
        rr = sy.real_roots(sqf.as_expr()) if False else None
        # largest real root: isolate
        iv = sqf.intervals(eps=sy.Rational(1, 10 ** 9))
        top = iv[-1][0] if iv else None
        odd_vanish = all(p.coeff_monomial(lam ** (len(ix) - k)) == 0 for k in range(1, len(ix) + 1, 2))
        extra = ''
        if tag == '0_1' and b == 1: extra = ' ; m(6) == 0 exactly: %s ; real roots > 6: %d' % (p.eval(6) == 0, sqf.count_roots(inf=6) - (1 if sqf.eval(6) == 0 else 0))
        if tag == '0_1' and b == 0:
            q, rem = sy.div(p, sy.Poly(lam ** 2 - 40, lam, domain='QQ')); sq = sy.sqrt(40)
            extra = ' ; (lam^2 - 40) divides m exactly: %s ; real roots > 13/2: %d (sqrt 40 = 6.3246)' % (rem.is_zero, sqf.count_roots(inf=sy.Rational(13, 2)))
        print('r = %s block %s n %d: distinct real roots %d ; largest real root in [%s, %s] ~ %.6f ; coefficients of odd co-degree all vanish: %s ; squarefree degree %d%s  (%.0fs)' % (
            r, lib681.BLK[b], len(ix), nreal, top[0], top[1], float((top[0] + top[1]) / 2), odd_vanish, sqf.degree(), extra, time.time() - t0)); sys.stdout.flush()
# family relations: m_r(lam) = rho^n m_s(lam / rho), i.e. coefficient of lam^(n-k) scales by rho^k ; with odd co-degree coefficients zero: by (rho^2)^(k/2)
def rel(ta, tb, rho2):
    out = []
    for b in (1, 0, 2, 3):
        if (ta, b) not in res or (tb, b) not in res: return None
        pa, pb = res[(ta, b)], res[(tb, b)]; n = pa.degree(); ok = True
        for k in range(0, n + 1):
            ca = pa.coeff_monomial(lam ** (n - k)); cb = pb.coeff_monomial(lam ** (n - k))
            if k % 2: ok &= (ca == 0 and cb == 0)
            else: ok &= (ca == cb * sy.Rational(rho2) ** (k // 2))
        out.append(ok)
    return out
print('relation m_{1/2}(lam) = rho^n m_0(lam/rho), rho^2 = 3/4, all coefficients, blocks (p,P-),(p,P+),(k,P+),(k,P-):', rel('1_2', '0_1', sy.Rational(3, 4)))
print('relation m_2 vs m_0 with rho^2 = -3:', rel('2_1', '0_1', -3))
print('relation m_3 vs m_2 with rho^2 = 8/3:', rel('3_1', '2_1', sy.Rational(8, 3)))
print('relation m_3 vs m_0 with rho^2 = -8:', rel('3_1', '0_1', -8))
print('control (must be False): m_2 vs m_0 with rho^2 = +3:', rel('2_1', '0_1', 3))
pickle.dump({k: [str(c) for c in v.all_coeffs()] for k, v in res.items()}, open('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/thresh_polys.pkl', 'wb'))
