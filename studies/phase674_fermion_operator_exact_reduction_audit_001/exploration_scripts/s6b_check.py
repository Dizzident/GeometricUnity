"""x675 s6b [float]: sharper frame-independence check for the chiral member: ratio det P_chiral / det P_control of the operator on
values at sample (s~, y), independent frame (x674, irrational) versus the exact rational frame.  (The power-sum comparison of s6
is dominated by cancellation for the chiral member: odd power sums vanish, exponents of size ~90/kappa.)"""
import sys, numpy as np
sys.argv = ['s6_float.py', 'none']
src = open('s6_float.py').read().split("mode = sys.argv[1]")[0]
exec(src)
import core
geo = core.Geom(); sp = core.Spin(1)
for r in (3, 0):
    A_nu, A_I, Bm, K0 = ops(r)
    op = core.Ops(geo, sp, r)
    f = lambda X: X[0].astype(float) / X[1]
    eA, eI, eB, eK = f(op.A_nu), f(op.A_I), f(op.B), f(op.K0)
    Kt = K0 - 2 * A_nu + A_I; eKt = eK - 2 * eA + eI
    for (s0, y0) in ((0.7, 0.0), (3.1, 1.3), (2 + 1j, 0.4), (40.0, 55.0), (0.0, 30.0)):
        for (s, e, kap) in ((1, 1, 1.0), (-1, 1, 1.0), (1, -1, 0.25), (-1, -1, 3.0)):
            P0 = s0 * A_nu + y0 * Bm + Kt; E0 = s0 * eA + y0 * eB + eKt
            a = np.linalg.slogdet(P0 + Mchiral(s, e, kap)); a0 = np.linalg.slogdet(P0)
            Me = core.Mop(sp, core.T_chiral4(sp, s), e) / (4 * kap)
            b = np.linalg.slogdet(E0 + Me); b0 = np.linalg.slogdet(E0)
            r1 = a[0] / a0[0] * np.exp(a[1] - a0[1]); r2 = b[0] / b0[0] * np.exp(b[1] - b0[1])
            Me2 = core.Mop(sp, core.T_chiral4(sp, -s), e) / (4 * kap)
            b2 = np.linalg.slogdet(E0 + Me2); r3 = b2[0] / b0[0] * np.exp(b2[1] - b0[1])
            print('[float] ray %d (s~,y) = (%s,%s) chiral s=%+d eps_C=%+d kappa=%g: det ratio to control, independent frame %.10g%+.3gj ; exact frame same s: %.10g%+.3gj ; exact frame opposite s: %.10g ; rel. diff (same s) %.2e'
                  % (r, s0, y0, s, e, kap, r1.real, r1.imag, r2.real, r2.imag, r3.real, abs(r1 - r2) / abs(r2)), flush=True)
