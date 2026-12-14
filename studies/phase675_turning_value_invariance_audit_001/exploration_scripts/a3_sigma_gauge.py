"""x676 a3: dependence of the D0 'turning values' on sig~ and on the gauge; exact.
(1) j = 9/2 and 7/2: trivariate P(s~, sig~, y) by sympy; the curve xi0(sig~) for real and imaginary sig~.
(2) all blocks: |TP(xi; sig~ = i tau)|^2 through the realified determinant (dimension 2n), exact, at tau in a list; real roots.
    and TP(xi; sig~ real) at sig~ = 1/10.
(3) gauge: N = -A_nu^-1 B, M0 = -A_nu^-1 K~.  j = 9/2: [N, M0] = 0, M0^2 = 1/4, N^2 = 8  => all solutions elementary.
    all blocks: Psi = om^{M0} Phi (an om-power gauge, regular singular at 0) gives om Phi' = om N(om) Phi whose coefficient
    matrix has NO zero eigenvalue at any om != 0 (det = om^n det N).
usage: a3_sigma_gauge.py <part> [j]"""
import sys, pickle, time
from fractions import Fraction as Fr
import numpy as np, sympy as sp
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x675')
from util import det_poly, poly_from, even_reduce
t0 = time.time()
part = sys.argv[1]
d = pickle.load(open(sys.argv[3] if len(sys.argv) > 3 else '/tmp/claude-1000/s/072839315055/scratchpad/x675/blocks_S.pkl', 'rb')); bl = d['blocks']
def M(X): return sp.Matrix(X.shape[0], X.shape[1], lambda i, j: sp.Rational(Fr(X[i, j]).numerator, Fr(X[i, j]).denominator))
s, sg, y, X, tau = sp.symbols('s sg y X tau')
if part == '1':
    for j in (Fr(9, 2),):
        b = bl[j]; A = M(b['A_nu']); AI = M(b['A_I']); B = M(b['B']); Kt = M(b['K0']) - 2 * A + AI
        P = sp.factor((s * A + sg * AI + y * B + Kt).det(method='berkowitz'))
        print('j = %s: P(s~,sig~,y) = %s' % (j, P))
        T = sp.factor(P.subs(s, 0))
        print('  D0 polynomial at general sig~: ', T)
        base = sp.factor_list(T)[1][0][0]
        q = sp.Poly(base.subs(y, sp.sqrt(X)), X)
        print('  as a polynomial in X = xi:', q.as_expr(), '  discriminant in X:', sp.factor(q.discriminant()))
        print('  roots: xi0 =', [sp.simplify(r) for r in sp.solve(q.as_expr(), X)])
        qi = sp.Poly(sp.expand(q.as_expr().subs(sg, sp.I * tau)), X)
        print('  at sig~ = i tau: ', sp.factor(qi.as_expr()), '  roots xi0(tau) =', [sp.factor(r) for r in sp.solve(qi.as_expr(), X)])
        print('  shift dependence at sig~ = 0: P(c, 0, y) = 0  <=>  xi in', [sp.factor(r) for r in set(sp.solve(sp.factor_list(sp.factor(P.subs({sg: 0, s: sp.Symbol('c'), y: sp.sqrt(X)})))[1][0][0], X) + sp.solve(sp.factor_list(sp.factor(P.subs({sg: 0, s: sp.Symbol('c'), y: sp.sqrt(X)})))[1][-1][0], X))])
if part == '2':
    j = Fr(sys.argv[2]); b = bl[j]; n = b['dim']
    A = b['A_nu']; AI = b['A_I']; B = b['B']; Kt = b['K0'] - 2 * A + AI
    def real_roots_report(co, lab, square):
        Py = poly_from(co, 'y'); Ry = even_reduce(Py)
        if Ry is None: print('  %s: not even in y' % lab); return
        q = Ry.sqf_part()
        iv = q.intervals()
        vals = sorted(float((lo + hi) / 2) for (lo, hi), m_ in [((q.refine_root(a_, b_, eps=sp.Rational(1, 10 ** 7)) if a_ != b_ else (a_, b_)), m_) for (a_, b_), m_ in iv])
        print('  %s: degree in xi %d, squarefree degree %d; real roots xi0 (float display of exact isolating intervals): %s' % (lab, Ry.degree(), q.degree(), [round(v, 7) for v in vals]))
    co, D, npr = det_poly(B, Kt); real_roots_report(co, 'sig~ = 0 (TP itself)', False)
    for sv in (Fr(1, 10), Fr(1, 2)):
        co, D, npr = det_poly(B, Kt + sv * AI); real_roots_report(co, 'sig~ = %s (real)' % sv, False)
    Z = np.empty((n, n), dtype=object); Z[:, :] = Fr(0)
    for tv in (Fr(1, 100), Fr(1, 10), Fr(1, 4), Fr(1, 2), Fr(1), Fr(2)):
        big_B = np.block([[B, Z], [Z, B]]); big_K = np.block([[Kt, -tv * AI], [tv * AI, Kt]])
        co, D, npr = det_poly(big_B, big_K)
        real_roots_report(co, 'sig~ = i*%s : |TP|^2 (realified, dim %d)' % (tv, 2 * n), True)
        print('     [%.0f s]' % (time.time() - t0)); sys.stdout.flush()
if part == '3':
    for j in sorted(bl):
        b = bl[j]; n = b['dim']
        if n > 40 and len(sys.argv) <= 3: continue
        A = M(b['A_nu']); AI = M(b['A_I']); B = M(b['B']); Kt = M(b['K0']) - 2 * A + AI
        Ai = A.inv(); N = -Ai * B; M0 = -Ai * Kt
        print('j = %s: N^2 = 8: %s ; (N^2-8)^2 = 0: %s ; [N, M0] = 0: %s ; minimal relation of M0: M0^2 = 1/4: %s ; charpoly(M0) = %s'
              % (j, N * N == 8 * sp.eye(n), (N * N - 8 * sp.eye(n)) ** 2 == sp.zeros(n, n), N * M0 == M0 * N, M0 * M0 == sp.eye(n) / 4, sp.factor(M0.charpoly(s).as_expr())))
        if N * M0 == M0 * N:
            print('   => the system om Psi\' = (y N + M0) Psi (y = +-om or +-i om) has the fundamental matrix om^{M0} exp(y N): every solution is')
            print('      om^{+-1/2} e^{+-sqrt(8) y} v  (elementary). On xi > 0 (y real) purely exponential, on xi < 0 purely oscillatory times om^{+-1/2};')
            print('      NO change of character at any finite xi. The D0 value 1/32 is the stationary point of om^{-1/2} e^{sqrt(8) om} (om = 1/(2 sqrt 8)).')
print('time %.0f s' % (time.time() - t0))
