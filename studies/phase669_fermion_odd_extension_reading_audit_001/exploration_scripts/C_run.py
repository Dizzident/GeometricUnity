# x670 part C driver: literal super-extension, quadratic fermion terms, small analogues n = 4 and n = 6.
import sys
import time
from fractions import Fraction as Fr
import numpy as np
import grass
from grass import GE, SM, ZERO
from superaction import (Setup, rand_background, zero_background, gamma_background, K_formula, D_formula,
                         Dbar_formula, eqmat, fmat)
from cl import find_C, lcg

OUT = []


def P(*a):
    s = " ".join(str(x) for x in a)
    print(s)
    OUT.append(s)
    sys.stdout.flush()


def blocks(su, S, commuting=False):
    """extract the four blocks of a quadratic form in (zb, nub; z, nu) and report leftovers"""
    zb, z = su.flat(su.zb), su.flat(su.z)
    res = {}
    used = set()
    for name, rows, cols in (("zz", zb, z), ("zn", zb, su.nu), ("nz", su.nub, z), ("nn", su.nub, su.nu)):
        K = [[ZERO for _ in cols] for _ in rows]
        cidx = {c: k for k, c in enumerate(cols)}
        ridx = {r: k for k, r in enumerate(rows)}
        for (i, j), v in S.c2.items():
            if i in ridx and j in cidx:
                K[ridx[i]][cidx[j]] += v
                used.add((i, j))
            elif j in ridx and i in cidx:
                K[ridx[j]][cidx[i]] += (v if commuting else -v)
                used.add((i, j))
        res[name] = np.array(K, dtype=object)
    left = {k: v for k, v in S.c2.items() if k not in used}
    return res, left


def nz(M):
    return int(np.count_nonzero(np.array(M, dtype=object) != 0))


def step1(su, seed, nE, kappa):
    n, N = su.n, su.N
    T, t, u = rand_background(su, seed)
    Pi = su.Pi(T, t)
    t0 = time.time()
    kin, cub, mass = su.action(Pi, u, nE=nE, kappa=kappa, parts=True)
    S = kin + cub + mass
    B, left = blocks(su, S)
    K = K_formula(su, T, t, u, nE, kappa)
    P("  [n=%d] unitary gauge, random dense T, t, u; nE=%s kappa=%s; engine time %.1fs" % (n, nE, kappa, time.time() - t0))
    P("     bilinears other than (zetabar, zeta):", len(left), " ; degree-1 terms:", len(S.c1))
    P("     PC1+PC2+PC3  K_engine == K_formula :", eqmat(B["zz"], K), " (entries %d, non-zero %d)" % (K.size, nz(K)))
    # parts
    Bk, _ = blocks(su, kin)
    Bc, _ = blocks(su, cub)
    Bm, _ = blocks(su, mass)
    Kk = K_formula(su, [[[ZERO] * N for _ in range(N)] for _ in range(n)], [ZERO] * n, u, nE, 0)
    Km = K_formula(su, T, t, [ZERO] * n, 0, kappa)
    Kc = K_formula(su, T, t, [ZERO] * n, nE, 0)
    P("     kinetic part alone  == -(nE/N) taubar^J G_JAB u^A tau^B :", eqmat(Bk["zz"], Kk))
    P("     cubic part alone    == -(2nE/(3N)) taubar^J ({T^A,G_JAB} - t^A G_JAB) tau^B :", eqmat(Bc["zz"], Kc))
    P("     mass part alone     == +(kappa/N) taubar_J tau^J :", eqmat(Bm["zz"], Km))
    # minimal-coupling comparison: is the cubic block equal to c * G_JAB (T^A - t^A) for some c ?
    Tz = [[[ZERO] * N for _ in range(N)] for _ in range(n)]
    best = None
    for cname, c3eff in (("1 (minimal, G left of T)", None),):
        Kmin = np.zeros((n * N, n * N), dtype=object)
        Kmin[:, :] = ZERO
        for J in range(n):
            for Bx in range(n):
                if J == Bx:
                    continue
                blk = np.zeros((N, N), dtype=object)
                blk[:, :] = ZERO
                for A in range(n):
                    if A in (J, Bx):
                        continue
                    Gm = (su.g3[(J, A, Bx)] if A < Bx else -su.g3[(J, Bx, A)]).astype(object) * Fr(1)
                    blk = blk + (Gm.dot(fmat(T[A])) - Gm * Fr(t[A])) * Fr(su.sig[A])
                Kmin[J * N:(J + 1) * N, Bx * N:(Bx + 1) * N] = blk * (Fr(-nE, N) * su.sig[J] * su.sig[Bx])
        P("     cubic block equals minimal coupling -(nE/N) taubar^J G_JAB (T^A - t^A) tau^B :", eqmat(Bc["zz"], Kmin))
        # proportional?
        a = np.array(Bc["zz"], dtype=object).ravel()
        b = Kmin.ravel()
        ratios = set()
        for x, y in zip(a, b):
            if y != 0:
                ratios.add(x / y)
            elif x != 0:
                ratios.add("inf")
            if len(ratios) > 3:
                break
        P("     entrywise ratios cubic/minimal (first few distinct):", [str(r) for r in list(ratios)[:4]])
    return T, t, u


def step2(su, seed):
    n, N = su.n, su.N
    T, t, u = zero_background(su, seed)
    Pi = su.Pi(T, t)
    ref = None
    P("  [n=%d] kinetic fermion block for O = -(cL Lhat + cR Rhat), T = 0:" % n)
    for (cL, cR) in ((1, 1), (1, -1), (2, 0), (0, 2), (1, 0), (3, -1)):
        kin, cub, mass = su.action(Pi, u, nE=1, kappa=0, cL=cL, cR=cR, parts=True)
        B, left = blocks(su, kin)
        if ref is None:
            ref = B["zz"]
        ok = eqmat(B["zz"], ref * Fr(cL + cR, 2))
        P("     (cL,cR) = (%d,%d): non-zero entries %d ; equals ((cL+cR)/2) x [E3A block]: %s" % (cL, cR, nz(B["zz"]), ok))


def step3(su, seed):
    n, N = su.n, su.N
    T, t, u = rand_background(su, seed)
    Pi = su.Pi(T, t)
    That = su.dress(Pi, u)
    D = D_formula(su, T, t, u)
    Db = Dbar_formula(su, T, t, u)
    ok1 = True
    ok2 = True
    ok3 = True
    ok4 = True
    for J in range(n):
        for i in range(N):
            # UR entry, degree 1: zeta_J[i] - (D nu)[J,i]
            want = GE.gen(su.z[J][i])
            for g in range(N):
                c = D[J * N + i, g]
                if c != 0:
                    want = want - GE.gen(su.nu[g], c)
            if not (That[J].a[i][N] == want):
                ok1 = False
            want = GE.gen(su.zb[J][i])
            for g in range(N):
                c = Db[g, J * N + i]
                if c != 0:
                    want = want - GE.gen(su.nub[g], c)
            if not (That[J].a[N][i] == want):
                ok2 = False
        # degree-2 even parts
        for i in range(N):
            for k in range(N):
                e = That[J].a[i][k]
                # nu_i zb_Jk - z_Ji nub_k - 1/2 ( nu_i (D nubar)_Jk - (D nu)_Ji nub_k )
                want = GE.gen(su.nu[i]) * GE.gen(su.zb[J][k]) - GE.gen(su.z[J][i]) * GE.gen(su.nub[k])
                dnb = GE()
                for g in range(N):
                    c = Db[g, J * N + k]
                    if c != 0:
                        dnb = dnb + GE.gen(su.nub[g], c)
                dn = GE()
                for g in range(N):
                    c = D[J * N + i, g]
                    if c != 0:
                        dn = dn + GE.gen(su.nu[g], c)
                want = want - (GE.gen(su.nu[i]) * dnb - dn * GE.gen(su.nub[k])).scale(Fr(1, 2))
                e2 = GE(ZERO, {}, dict(e.c2))
                if not (e2 == want) or e.c0 != T[J][i][k]:
                    ok3 = False
        e = That[J].a[N][N]
        want = GE()
        for i in range(N):
            dn = GE()
            dnb = GE()
            for g in range(N):
                c = D[J * N + i, g]
                if c != 0:
                    dn = dn + GE.gen(su.nu[g], c)
                c = Db[g, J * N + i]
                if c != 0:
                    dnb = dnb + GE.gen(su.nub[g], c)
            want = want + GE.gen(su.nub[i]) * GE.gen(su.z[J][i]) - GE.gen(su.zb[J][i]) * GE.gen(su.nu[i])
            want = want - (GE.gen(su.nub[i]) * dn - dnb * GE.gen(su.nu[i])).scale(Fr(1, 2))
        e2 = GE(ZERO, {}, dict(e.c2))
        if not (e2 == want) or e.c0 != t[J]:
            ok4 = False
    P("  [n=%d] dressing That = g Pi g^-1 - dg g^-1, g = exp[[0,nu],[nubar,0]], random T,t,u:" % n)
    P("     odd part:   tauhat = zeta - d_A nu  (d_A nu = d nu + T nu - nu t):", ok1)
    P("     odd part:   tauhatbar = zetabar - d_A nubar (d_A nubar = d nubar - nubar T + t nubar):", ok2)
    P("     even part:  That_UL = T + (nu zetabar - zeta nubar) - 1/2 (nu d_A nubar - d_A nu nubar):", ok3)
    P("     even part:  that_LR = t + (nubar zeta - zetabar nu) - 1/2 (nubar d_A nu - d_A nubar nu):", ok4)


def step4(su, name, T, t, u, nE, kappa, check_onshell=True):
    n, N = su.n, su.N
    Pi = su.Pi(T, t)
    t0 = time.time()
    That = su.dress(Pi, u)
    S = su.action(That, u, nE=nE, kappa=kappa)
    B, left = blocks(su, S)
    K = K_formula(su, T, t, u, nE, kappa)
    D = D_formula(su, T, t, u)
    Db = Dbar_formula(su, T, t, u)
    P("  [n=%d] full quadratic action in (zeta, nu) on background '%s'; nE=%s kappa=%s; engine %.1fs"
      % (n, name, nE, kappa, time.time() - t0))
    if check_onshell:
        cnt, tot = su.bos_gradient_nonzero(T, t, u, nE, kappa)
        P("     bosonic gradient: %d of %d components non-zero at this background (0 = it solves the bosonic equation)" % (cnt, tot))
    P("     leftover bilinears (not barred x unbarred):", len(left))
    r_zz = eqmat(B["zz"], K)
    r_zn = eqmat(B["zn"], -K.dot(D))
    r_nz = eqmat(B["nz"], -Db.dot(K))
    r_nn = eqmat(B["nn"], Db.dot(K).dot(D))
    P("     K_zz == K :", r_zz, "| K_zn == -K D :", r_zn, "| K_nz == -Dbar K :", r_nz, "| K_nn == Dbar K D :", r_nn)
    P("     i.e. I2(zeta,nu) == I_F[zeta - d_A nu] :", r_zz and r_zn and r_nz and r_nn)
    P("     non-zero entries: K_zz %d, K_zn %d, K_nz %d, K_nn %d" % (nz(B["zz"]), nz(B["zn"]), nz(B["nz"]), nz(B["nn"])))
    return B, K, D, Db


def trivial_structure(su, seed, nE, kappa):
    """explicit comparison with the block form predicted in PC6 at T = 0"""
    n, N = su.n, su.N
    T, t, u = zero_background(su, seed)
    B, K, D, Db = step4(su, "trivial T=0", T, t, u, nE, kappa)
    sig = su.sig
    # predicted pieces
    #  zn block: -(kappa/N) g^JJ u_J   (zetabar^J d_J nu with coefficient -kappa/N)
    zn = np.zeros((n * N, N), dtype=object)
    zn[:, :] = ZERO
    nzb = np.zeros((N, n * N), dtype=object)
    nzb[:, :] = ZERO
    for J in range(n):
        for a in range(N):
            zn[J * N + a, a] = -Fr(kappa, N) * sig[J] * u[J]
            nzb[a, J * N + a] = +Fr(kappa, N) * sig[J] * u[J]
    u2 = sum(sig[J] * u[J] * u[J] for J in range(n))
    nn = np.eye(N, dtype=object) * (-Fr(kappa, N) * u2)
    P("     PC6 at T=0: K_zn == -(kappa/N) [zetabar^J u_J nu]  :", eqmat(B["zn"], zn))
    P("                 K_nz == +(kappa/N) [nubar u_J zeta^J]  (= -(kappa/N) (d_J nubar) zeta^J):", eqmat(B["nz"], nzb))
    P("                 K_nn == -(kappa/N) u.u  [= +(kappa/N) (d nubar).(d nu), second order] :", eqmat(B["nn"], nn),
      " (u.u = %s)" % u2)
    P("                 with kappa = 0 the blocks K_zn, K_nz, K_nn vanish identically: see next run")


def variants(su, seed):
    n, N = su.n, su.N
    P("  [n=%d] declared variants (kinetic+mass blocks at T = 0, nE = 1, kappa = 5; dressed action)" % n)
    T, t, u = zero_background(su, seed)
    # V1: no dual
    Pi = su.Pi(T, t, bar=False)
    Nm_backup = su.Nmat
    def Nmat_nobar():
        M = SM(N + 1)
        for i in range(N):
            M.a[i][N] = GE.gen(su.nu[i])
        return M
    su.Nmat = Nmat_nobar
    S = su.action(su.dress(Pi, u), u, nE=1, kappa=5)
    su.Nmat = Nm_backup
    P("     V1  (odd part S only, no dual): number of fermion bilinears in the action:", len(S.c2), "; degree-1:", len(S.c1))
    # V2 statistics
    Pi = su.Pi(T, t)
    for label, comm, pairing in (("V0  anticommuting, str", False, "str"), ("V2a anticommuting, tr ", False, "tr"),
                                 ("V2b commuting,     str", True, "str"), ("V2c commuting,     tr ", True, "tr")):
        grass.COMMUTING[0] = comm
        kin, cub, mass = su.action(Pi, u, nE=1, kappa=5, pairing=pairing, parts=True)
        Bk, lk = blocks(su, kin, commuting=comm)
        Bm, lm = blocks(su, mass, commuting=comm)
        P("     %s: kinetic zz non-zero entries %d ; mass zz non-zero entries %d ; leftovers %d/%d"
          % (label, nz(Bk["zz"]), nz(Bm["zz"]), len(lk), len(lm)))
    grass.COMMUTING[0] = False
    # V3 contraction side, full dressed action block pattern
    for label, cL, cR in (("V0  E3A  (1,1)", 1, 1), ("V3a left (2,0)", 2, 0), ("V3b right(0,2)", 0, 2), ("V3c comm (1,-1)", 1, -1)):
        S = su.action(su.dress(Pi, u), u, nE=1, kappa=5, cL=cL, cR=cR)
        B, left = blocks(su, S)
        P("     %s: non-zero entries zz %d, zn %d, nz %d, nn %d" % (label, nz(B["zz"]), nz(B["zn"]), nz(B["nz"]), nz(B["nn"])))
    # kappa = 0
    S = su.action(su.dress(Pi, u), u, nE=1, kappa=0)
    B, left = blocks(su, S)
    P("     V0 with kappa = 0: non-zero entries zz %d, zn %d, nz %d, nn %d  (nu drops out entirely)"
      % (nz(B["zz"]), nz(B["zn"]), nz(B["nz"]), nz(B["nn"])))


def variant_osp(su, seed):
    """V1': single real spinor, zetabar = zeta^T C; T in the algebra of C; kinetic and mass blocks."""
    n, N = su.n, su.N
    Cm, _ = find_C(su.G, -1)
    Cp, _ = find_C(su.G, +1)
    rnd = lcg(seed)
    u = [Fr(rnd(1, 4)) for _ in range(n)]
    for cname, C in (("C_+", Cp), ("C_-", Cm)):
        Pi = []
        for J in range(n):
            M = SM(N + 1)
            for i in range(N):
                M.a[i][N] = GE.gen(su.z[J][i])
                # (zeta^T C)_i = sum_k zeta_k C[k,i]
                e = GE()
                for k in range(N):
                    if C[k, i] != 0:
                        e = e + GE.gen(su.z[J][k], int(C[k, i]))
                M.a[N][i] = e
            Pi.append(M)
        kin, cub, mass = su.action(Pi, u, nE=1, kappa=5, parts=True)
        P("     V1' n=%d single real spinor with taubar = tau^T %s (%s): kinetic bilinears %d, mass bilinears %d"
          % (n, cname, "antisymmetric" if np.array_equal(C, -C.T) else "symmetric", len(kin.c2), len(mass.c2)))


def sources(su, seed, nE):
    """coefficient of the E3A(tau ^ taubar) source in the gradient with respect to T"""
    n, N = su.n, su.N
    sig = su.sig
    T, t, u = rand_background(su, seed)
    t = [ZERO] * n
    Pi = su.Pi(T, t)
    kin, cub, mass = su.action(Pi, u, nE=nE, kappa=0, parts=True)
    # E3A(tau^taubar)_A = - sum_{a<b} g^aa g^bb {G_Aab, tau_a taubar_b - tau_b taubar_a}
    S = GE()
    for A in range(n):
        acc = [[GE() for _ in range(N)] for _ in range(N)]
        for a in range(n):
            for b in range(a + 1, n):
                if A in (a, b):
                    continue
                Gm = su.g3[(A, a, b)]
                s = sig[a] * sig[b]
                W = [[GE.gen(su.z[a][i]) * GE.gen(su.zb[b][k]) - GE.gen(su.z[b][i]) * GE.gen(su.zb[a][k])
                      for k in range(N)] for i in range(N)]
                for i in range(N):
                    for k in range(N):
                        c = int(Gm[i, k])
                        if c != 0:
                            for j in range(N):
                                acc[i][j] = acc[i][j] - W[k][j].scale(c * s)      # -G W
                                acc[j][k] = acc[j][k] - W[j][i].scale(c * s)      # -W G
        # <T, X> contribution: g^AA (-1/N) tr(T_A X_A)
        for i in range(N):
            for k in range(N):
                if T[A][i][k] != 0:
                    S = S + acc[k][i].scale(Fr(-1, N) * sig[A] * T[A][i][k])
    r = None
    for c in (Fr(1), Fr(2, 3), Fr(1, 3), Fr(4, 3), Fr(1, 2)):
        if GE(ZERO, {}, dict(cub.c2)) == S.scale(c * nE):      # compare the fermion-bilinear parts only
            r = c
    P("  [n=%d] boson-fermion cubic term == c * nE * <T, E3A(tau ^ taubar)> with c =" % n, r,
      " (naive Euler-Lagrange form would have c = 1; transgression weight gives 2 c3 = 2/3)")


def main():
    P("x670 part C - literal super-extension of the first-order action; exact rational Grassmann arithmetic")
    P("conventions: predictions_before_run.txt C0-C5; generators carry lower form indices; S = sum theta_row K theta_col")
    ms = [int(x) for x in sys.argv[1:]] or [2, 3]
    for m in ms:
        su = Setup(m)
        n = su.n
        P("")
        P("=" * 78)
        P("n = %d (Cl(%d,%d)), N = %d, superalgebra gl(%d|1)" % (n, m, m, su.N, su.N))
        step1(su, 100 + m, Fr(3), Fr(5))
        step2(su, 200 + m)
        step3(su, 300 + m)
        trivial_structure(su, 400 + m, Fr(3), Fr(5))
        # on-shell gamma background: kappa = -2(n-1)(n-2) nE x0
        x0 = Fr(1, 2)
        nE = Fr(3)
        kap = -2 * (n - 1) * (n - 2) * nE * x0
        T, t, u = gamma_background(su, x0, 500 + m)
        step4(su, "T0 = x0 G, x0=1/2, kappa = -2(n-1)(n-2) nE x0 = %s" % kap, T, t, u, nE, kap)
        # the same background with a wrong kappa (off-shell): formula must fail by the EL-proportional terms
        step4(su, "T0 = x0 G with kappa = 7 (not a solution)", T, t, u, nE, Fr(7))
        if m == 2:
            T, t, u = rand_background(su, 600 + m)
            step4(su, "generic random T (not a solution)", T, t, u, Fr(3), Fr(5), check_onshell=False)
        variants(su, 700 + m)
        variant_osp(su, 800 + m)
        sources(su, 900 + m, Fr(3))
    with open("/tmp/claude-1000/s/072839315055/scratchpad/x670/out_C_superaction_n%s.txt" % "_".join(str(2 * m) for m in ms), "w") as f:
        f.write("\n".join(OUT) + "\n")


if __name__ == "__main__":
    main()
