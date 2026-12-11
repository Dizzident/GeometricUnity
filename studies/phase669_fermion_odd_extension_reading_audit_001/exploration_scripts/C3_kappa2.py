# x670: the zeroth-order nubar-nu term of the literal extension (the slot where the draft's diagram 10.10 prints kappa_2).
# Engine (n = 4, 6) at u = 0 on the on-shell background T0 = x0 G, and the matrix identity at n = 14.
import sys
from fractions import Fraction as Fr
import numpy as np
from grass import ZERO
from superaction import Setup, gamma_background, zero_background
from C_run import blocks, nz
from cl import gammas
OUT = []
def P(*a):
    s = " ".join(str(x) for x in a); print(s); OUT.append(s); sys.stdout.flush()
P("x670 - zeroth-order nubar-nu term (the kappa_2 slot) in the literal extension; exact")
for m in (2, 3):
    su = Setup(m); n, N = su.n, su.N
    for x0, nE in ((Fr(1, 2), Fr(3)), (Fr(-2, 3), Fr(5, 7))):
        kap = -2 * (n - 1) * (n - 2) * nE * x0
        T, t, u = gamma_background(su, x0, 1)
        u = [ZERO] * n
        S = su.action(su.dress(su.Pi(T, t), u), u, nE=nE, kappa=kap)
        B, left = blocks(su, S)
        want = np.eye(N, dtype=object) * (Fr(2, 3) * n * (n - 1) * (n - 2) * nE * x0 ** 3 / N)
        alt = np.eye(N, dtype=object) * (-Fr(n, 3 * N) * kap * x0 ** 2)
        P("  n=%d, x0=%s, nE=%s, kappa=%s (on-shell), u=0: K_nn == (2/3) n(n-1)(n-2) nE x0^3 / N * 1 : %s ; == -(n/(3N)) kappa x0^2 * 1 : %s"
          % (n, x0, nE, kap, bool(np.all(B["nn"] == want)), bool(np.all(B["nn"] == alt))))
    T, t, u = zero_background(su, 1); u = [ZERO] * n
    S = su.action(su.dress(su.Pi(T, t), u), u, nE=3, kappa=5)
    B, left = blocks(su, S)
    P("  n=%d, trivial background, u=0: K_nn non-zero entries: %d (no zeroth-order nubar-nu term at T = 0)" % (n, nz(B["nn"])))
G, sig = gammas(7); n, N = 14, 128
a, b = -16, 312          # units of x0, Ktilde = a G_J G_B + b g_JB
Z = np.zeros((N, N), dtype=np.int64)
for J in range(n):
    for Bx in range(n):
        Kt = (b * sig[J] * np.eye(N, dtype=np.int64)) if J == Bx else a * (G[J] @ G[Bx])
        Z += sig[J] * sig[Bx] * (G[J] @ Kt @ G[Bx])
P("  n=14: sum_JB G^J (a G_JB + b g_JB) G^B == n[(n-1)a + b] * 1 = %d * 1 for (a,b) = (-16, 312): %s"
  % (n * ((n - 1) * a + b), bool(np.array_equal(Z, n * ((n - 1) * a + b) * np.eye(N, dtype=np.int64)))))
P("        => at T0 (flat, on-shell) the zeroth-order nubar-nu coefficient is (nE/128) * 1456 x0^3 = (91/8) nE x0^3 = -(7/192) kappa_1 x0^2 ;")
P("           it is 0 at T = 0. It is not an independent coupling, and nu is pure gauge in the extension.")
open("/tmp/claude-1000/s/072839315055/scratchpad/x670/out_C3_kappa2.txt", "w").write("\n".join(OUT) + "\n")
