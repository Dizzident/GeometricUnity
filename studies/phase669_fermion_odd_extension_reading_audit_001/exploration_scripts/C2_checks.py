# x670 part C, additional exact checks announced in the predictions file (R1, PC9 details, PC10, V5).
import sys
from fractions import Fraction as Fr
import numpy as np
from cl import gammas, lcg
from grass import GE, ZERO
from superaction import Setup, rand_background, zero_background, K_formula, eqmat
from C_run import blocks, nz

OUT = []


def P(*a):
    s = " ".join(str(x) for x in a)
    print(s)
    OUT.append(s)
    sys.stdout.flush()


def r1_identity(m, seed):
    """G_jab xi^ab (sum over a<b, antisymmetric spinor-valued two-form xi) = -2 [ rho_j - (1/2) G_j sigma ],
    rho_j = G^b xi_jb (Ricci-like Clifford contraction), sigma = G^j rho_j (scalar-like)."""
    G, sig = gammas(m)
    n, N = 2 * m, 2 ** m
    rnd = lcg(seed)
    xi = {}
    for a in range(n):
        for b in range(a + 1, n):
            v = np.array([rnd(-3, 3) for _ in range(N)], dtype=np.int64)
            xi[(a, b)] = v
            xi[(b, a)] = -v
    ok = True
    for j in range(n):
        lhs = np.zeros(N, dtype=np.int64)
        for a in range(n):
            for b in range(a + 1, n):
                if j in (a, b):
                    continue
                lhs += sig[a] * sig[b] * (G[j] @ G[a] @ G[b] @ xi[(a, b)])
        rho = []
        for jj in range(n):
            r = np.zeros(N, dtype=np.int64)
            for b in range(n):
                if b != jj:
                    r += sig[b] * (G[b] @ xi[(jj, b)])
            rho.append(r)
        sigma = np.zeros(N, dtype=np.int64)
        for jj in range(n):
            sigma += sig[jj] * (G[jj] @ rho[jj])
        # sum_{a<b} G_jab xi^ab = (1/2) sum_{a,b}: the identity with the a<b sum reads  -[ rho_j - (1/2) G_j sigma ]
        rhs2 = -(2 * rho[j] - G[j] @ sigma)       # twice the right-hand side
        if not np.array_equal(2 * lhs, rhs2):
            ok = False
    P("  n=%d: sum_{a<b} G_jab xi^ab == -[ rho_j - (1/2) G_j sigma ]  (Einstein form 'Ricci-like minus half metric times scalar-like'): %s"
      % (2 * m, ok))


def v3_and_v5(m, seed):
    su = Setup(m)
    n, N = su.n, su.N
    T, t, u = rand_background(su, seed)
    Pi = su.Pi(T, t)
    ref = None
    for (cL, cR) in ((1, 1), (2, 0), (0, 2)):
        kin, cub, mass = su.action(Pi, u, nE=1, kappa=0, cL=cL, cR=cR, parts=True)
        B, _ = blocks(su, cub)
        if ref is None:
            ref = B["zz"]
            continue
        P("  n=%d: boson-fermion cubic block for (cL,cR)=(%d,%d) equals the E3A one: %s" % (n, cL, cR, eqmat(B["zz"], ref)))
    kin, cub, mass = su.action(Pi, u, nE=3, kappa=5, c3=Fr(2, 3), parts=True)
    B, _ = blocks(su, kin + cub + mass)
    P("  n=%d: V5 (cubic coefficient 2/3 T^T): K_engine == K_formula(c3=2/3), i.e. coupling (4/3)({T,G} - tG): %s"
      % (n, eqmat(B["zz"], K_formula(su, T, t, u, 3, 5, c3=Fr(2, 3)))))
    # V4: sl identification t = tr T
    t2 = [sum(T[J][i][i] for i in range(N)) for J in range(n)]
    Pi2 = su.Pi(T, t2)
    S = su.action(Pi2, u, nE=3, kappa=5)
    B, _ = blocks(su, S)
    P("  n=%d: V4 (sl: t = tr T): K_engine == K_formula: %s ; (t = 0): %s"
      % (n, eqmat(B["zz"], K_formula(su, T, t2, u, 3, 5)),
         eqmat(blocks(su, su.action(su.Pi(T, [ZERO] * n), u, nE=3, kappa=5))[0]["zz"], K_formula(su, T, [ZERO] * n, u, 3, 5))))


def pc10(m, seed):
    """free quadratic forms on (zeta, nu) at T = 0 in the momentum model:
       Q = zetabar^J [G_JAB u^A + mm g_JB] zeta^B + al zetabar^J u_J nu + be (d_J nubar) zeta^J + ga (d nubar).(d nu)
    (d nubar = -u nubar).  Shift: delta nu = c eta, delta zeta_J = u_J eta, delta nubar = cb etabar,
    delta zetabar_J = -u_J etabar.  Invariance conditions solved exactly (sympy)."""
    import sympy as sp
    G, sig = gammas(m)
    n, N = 2 * m, 2 ** m
    rnd = lcg(seed)
    u = [sp.Integer(rnd(1, 4)) for _ in range(n)]
    mm, al, be, ga, c, cb = sp.symbols('mm al be ga c cb')
    # operator blocks (rows: zetabar_J, nubar ; cols: zeta_B, nu), lower-index generators
    Kzz = sp.zeros(n * N, n * N)
    for J in range(n):
        for B in range(n):
            blk = sp.zeros(N, N)
            if J == B:
                blk += mm * sig[J] * sp.eye(N)
            else:
                for A in range(n):
                    if A in (J, B):
                        continue
                    blk += sig[J] * sig[B] * sig[A] * u[A] * sp.Matrix((G[J] @ G[A] @ G[B]).tolist())
            Kzz[J * N:(J + 1) * N, B * N:(B + 1) * N] = blk
    Kzn = sp.zeros(n * N, N)
    Knz = sp.zeros(N, n * N)
    for J in range(n):
        Kzn[J * N:(J + 1) * N, :] = al * sig[J] * u[J] * sp.eye(N)
        Knz[:, J * N:(J + 1) * N] = -be * sig[J] * u[J] * sp.eye(N)
    u2 = sum(sig[J] * u[J] ** 2 for J in range(n))
    Knn = -ga * u2 * sp.eye(N)
    # variation: columns: delta(zeta; nu) = (u_B eta ; c eta) -> Pcol ; rows: delta(zetabar; nubar) = (-u_J etabar ; cb etabar)
    Pcol = sp.zeros(n * N + N, N)
    Prow = sp.zeros(N, n * N + N)
    for J in range(n):
        Pcol[J * N:(J + 1) * N, :] = u[J] * sp.eye(N)
        Prow[:, J * N:(J + 1) * N] = -u[J] * sp.eye(N)
    Pcol[n * N:, :] = c * sp.eye(N)
    Prow[:, n * N:] = cb * sp.eye(N)
    M = sp.Matrix(sp.BlockMatrix([[Kzz, Kzn], [Knz, Knn]]))
    c1 = (M * Pcol)          # coefficient of (zetabar, nubar) ... eta
    c2 = (Prow * M)          # coefficient of etabar ... (zeta, nu)
    eqs = set()
    for e in list(c1) + list(c2):
        e = sp.expand(e)
        if e != 0:
            eqs.add(e)
    sol = sp.solve(list(eqs), [al, be, ga], dict=True)
    P("  n=%d: gauge-type part G_JAB u^A u^B = 0 holds (kinetic term invariant by itself): %s"
      % (2 * m, (Kzz.subs(mm, 0) * Pcol[:n * N, :]) == sp.zeros(n * N, N)))
    P("        invariance of Q under the compensated shift <=> (al, be, ga) =", sol,
      "  [draft's printed operator: mm = 0, ga = 0, al, be != 0]")
    # draft pattern: mm=0, ga=0
    eqd = [e.subs({mm: 0, ga: 0}) for e in eqs]
    sold = sp.solve([e for e in eqd if e != 0], [al, be], dict=True)
    P("        with mm = 0 and ga = 0 (zero nu-nu block, no zeta mass term), any c, cb: solutions (al, be) =", sold)


def main():
    P("x670 part C additional checks (exact)")
    P("R1: the degree-three one-sided contraction on a spinor-valued two-form in Einstein form")
    for m, seed in ((2, 1), (3, 2), (7, 3)):
        r1_identity(m, seed)
    P("PC9 details: V3, V4, V5")
    for m, seed in ((2, 4), (3, 5)):
        v3_and_v5(m, seed)
    P("PC10: is the printed block pattern compatible with a compensated odd shift?")
    for m, seed in ((2, 6), (2, 9), (3, 7)):   # seed 6 at n=4 has u.u = 0 (ga drops out there); seed 9 added
        pc10(m, seed)
    with open("/tmp/claude-1000/s/072839315055/scratchpad/x670/out_C2_checks.txt", "w") as f:
        f.write("\n".join(OUT) + "\n")


if __name__ == "__main__":
    main()
