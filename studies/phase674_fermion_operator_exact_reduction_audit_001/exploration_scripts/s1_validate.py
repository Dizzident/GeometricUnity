"""x675 s1: validation of geometry, spin representation, symbol covariance, ray-gauge operators (exact) and frozen determinants (mod p)."""
import sys, time, random
from fractions import Fraction as Fr
import numpy as np
from core import *
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x673')
from geo import det_modp, rank_modp, P1, P2

t0 = time.time()
geo = Geom(); sp = Spin(1)
print('frame Gram = diag', ETAF, ' five =', FIVE)
Ric = geo.ricci()
diag = [Ric[a][a] * ETAF[a] for a in range(14)]
off = all(Ric[a][b] == 0 for a in range(14) for b in range(14) if a != b)
print('V1 Ricci diagonal:', off, ' Ric/g on five:', sorted(set(diag[a] for a in FIVE)), ' on nine:', sorted(set(diag[a] for a in NINE)), ' R =', sum(diag))
assert off and all(diag[a] == Fr(1, 4) for a in FIVE) and all(diag[a] == Fr(-5, 4) for a in NINE)
# first Bianchi
ok = True
for a in range(14):
    for b in range(a):
        Rab = geo.Rmat(a, b)
        for c in range(b):
            Rbc = geo.Rmat(b, c); Rca = geo.Rmat(c, a)
            for d in range(14):
                if Rab[d][c] + Rbc[d][a] + Rca[d][b] != 0: ok = False
print('V1b first Bianchi identity on all triples:', ok); assert ok

# V2 spin representation
random.seed(1)
ok = True
for trial in range(3):
    A = [[Fr(0)] * 14 for _ in range(14)]
    for c in range(14):
        for d in range(c):
            x = Fr(random.randint(-3, 3)); A[c][d] = x; A[d][c] = -x * ETAF[c] * ETAF[d]    # eta_c A^c_d = - eta_d A^d_c
    s4, den = sp.s4(A)
    for f in range(14):
        lhs = s4 @ sp.G[f] - sp.G[f] @ s4
        rhs = sum(int(A[d][f] * den) * sp.G[d] for d in range(14))
        if not np.array_equal(lhs, rhs): ok = False
print('V2a [s(A),gamma_f] = gamma_d A^d_f on 3 random so(7,7) elements:', ok); assert ok
sig = [sigma_unit(sp, a) for a in range(14)]
import scipy.sparse as ssp
sigsp = [ssp.csr_matrix(x) for x in sig]
ok = True; cnt = 0
for c in range(14):
    for d in range(c):
        A = [[Fr(0)] * 14 for _ in range(14)]
        A[c][d] = Fr(1); A[d][c] = Fr(-ETAF[c] * ETAF[d])
        R, D = rho(sp, A); Rsp = ssp.csr_matrix(R)
        for P in range(14):
            lhs = (Rsp @ sigsp[P] - sigsp[P] @ Rsp).toarray()
            # (A.P)_c' = - A^b_c' P_b = -A[P][c']
            rhs = sum(int(-A[P][cc] * D) * sig[cc] for cc in range(14))
            if not np.array_equal(lhs, rhs): ok = False
            cnt += 1
print('V2b symbol covariance rho(A) sigma(P) - sigma(P) rho(A) = sigma(A.P) for all 91 generators x 14 covectors (%d identities):' % cnt, ok); assert ok

# V3 spinor curvature: E3A-type contraction of the spin curvature
Rs = {}
for a in range(14):
    for b in range(a):
        s4, den = sp.s4(geo.Rmat(a, b)); Rs[(a, b)] = (s4, den); Rs[(b, a)] = (-s4, den)
res = []
okV3 = True
for j in range(14):
    acc = np.zeros((NS, NS), dtype=object)
    for a in range(14):
        for b in range(14):
            if len({a, b, j}) < 3: continue
            s4, den = Rs[(a, b)]
            acc = acc + (sp.G[j] @ sp.Gup[a] @ sp.Gup[b] @ s4).astype(object) * Fr(1, den)
    # proportional to gamma_j ?
    nz = np.argwhere(sp.G[j] != 0)[0]
    c = Fr(acc[nz[0], nz[1]]) / int(sp.G[j][nz[0], nz[1]])
    if not all(acc[x, y] == c * int(sp.G[j][x, y]) for x in range(NS) for y in range(NS)): okV3 = False
    res.append(c)
print('V3 sum_{a,b} gamma_j gamma^a gamma^b s(R(f_a,f_b)) = c_j gamma_j:', okV3, ' c_j on five:', sorted(set(res[a] for a in FIVE)), ' on nine:', sorted(set(res[a] for a in NINE)),
      ' (phase673: Einstein eigenvalues 21/4 and 15/4; here the unordered double sum, so 2 x (1/2) x ...)')
assert okV3
# simple gamma-trace identity: sum_b gamma^b s(R(a,b)) = k * Ric_a^c gamma_c
vals = set()
for a in range(14):
    acc = np.zeros((NS, NS), dtype=object)
    for b in range(14):
        if b == a: continue
        s4, den = Rs[(a, b)]
        acc = acc + (sp.Gup[b] @ s4).astype(object) * Fr(1, den)
    nz = np.argwhere(sp.G[a] != 0)[0]
    c = Fr(acc[nz[0], nz[1]]) / int(sp.G[a][nz[0], nz[1]])
    assert all(acc[x, y] == c * int(sp.G[a][x, y]) for x in range(NS) for y in range(NS))
    vals.add(c / diag[a])
print('V3b sum_b gamma^b s(R(a,b)) = k Ric_a^c gamma_c with k in', vals)

# ray-gauge operators
for r in (3, 0):
    side = 'S' if r == 3 else 'T'
    op = Ops(geo, sp, r)
    nu = op.nu; tr = op.tr
    gnn = sum(ETAF[a] * nu[a] * nu[a] for a in range(14)); gtt = sum(ETAF[a] * tr[a] * tr[a] for a in range(14)); gnt = sum(ETAF[a] * nu[a] * tr[a] for a in range(14))
    a5 = sum(ETAF[a] * nu[a] ** 2 for a in FIVE); b9 = sum(ETAF[a] * nu[a] ** 2 for a in NINE)
    print('side', side, ' g^-1(nu,nu) =', gnn, ' g^-1(tr,tr) =', gtt, ' g^-1(nu,tr) =', gnt, ' nu.nu on five/nine:', a5, b9, ' denominators C, C_K:', op.C[1], op.CK[1])
    # V4 equivariance replacement on the covector field Psi(p) = p (vector representation only)
    F = geo.F
    okV4 = True
    for i in range(4):
        if i == r: continue
        k = geo.kidx(i, r); Kri = F[14 + k][r][i]
        fr_e = {0: 0, 1: 1, 2: 9, 3: 11}
        # (rho(K) zeta)_c = -K^b_c zeta_b ; Psi(p0) = theta^r (components delta_{c, e_r});  expected  -rho(K)Psi/K^r_i = theta^i
        out = [-(-geo.K[k][fr_e[r]][c]) / Kri for c in range(14)]
        exp = [Fr(1) if c == fr_e[i] else Fr(0) for c in range(14)]
        if out != exp: okV4 = False
    print('  V4 transverse derivative of Psi(p) = p from equivariance:', okV4); assert okV4
    # V5 commutation with the stabiliser
    okV5 = True
    for k in op.stab:
        R, D = rho(sp, geo.K[k])
        for nm in ('A_nu', 'A_I', 'B', 'K0'):
            X = getattr(op, nm)[0]
            if not np.array_equal(imul(R, X), imul(X, R)): okV5 = False
        Cc = op.C[0]
        if not np.array_equal(imul(R, Cc), imul(Cc, R)): okV5 = False
        for s in (1, -1):
            for epsC in (1, -1):
                Mx = Mop(sp, T_chiral4(sp, s), epsC)
                if not np.array_equal(imul(R, Mx), imul(Mx, R)): okV5 = False
        Mx = Mop(sp, T_plain4(sp), 1)
        if not np.array_equal(imul(R, Mx), imul(Mx, R)): okV5 = False
    print('  V5 A_nu, A_I, B, C, C+C_K, M(chiral +-, eps_C +-), M(plain) commute with the stabiliser', [geo.Knames[k] for k in op.stab], ':', okV5); assert okV5
    # C alone commutes with all of so(1,3); C_K alone with the full so(1,3)?
    allh = True
    for k in range(6):
        R, D = rho(sp, geo.K[k])
        if not np.array_equal(imul(R, op.C[0]), imul(op.C[0], R)): allh = False
    print('  C commutes with all of so(1,3):', allh)
    # V6 frozen determinants mod p at P = s nu + y theta^r
    for (s0, y0) in ((3, 5),):
        for p in (P1, P2):
            An, dn = op.A_nu
            # det(s A_nu + y B) ; A_nu = An/dn
            Mx = (s0 * An + y0 * dn * op.B[0])
            d = det_modp(Mx, p)
            PP = Fr(s0 * s0) * gnn + y0 * y0 * ETA4[r]
            exp = pow(144, 64, p) * pow(int(PP.numerator) * pow(int(PP.denominator), p - 2, p) % p, 960, p) % p * pow(dn, NV, p) % p
            print('  V6 det(s A_nu + y B) at (s,y) = (%d,%d) mod %d: equals 144^64 (P.P)^960 with P.P = %s:' % (s0, y0, p, PP), d == exp)
            assert d == exp
    # with T on (chiral), connection dropped: phase673 closed form.  m M^ = (1/(4 kappa)) Mop(T_chiral4)
    for s in ((1, -1) if r == 0 else (1,)):
        for epsC in ((1, -1) if r == 0 else (1,)):
            Mx4 = Mop(sp, T_chiral4(sp, s), epsC)
            s0, y0, kap = 3, 5, 2
            for p in (P1,):
                An, dn = op.A_nu
                X = 4 * kap * (s0 * An + y0 * dn * op.B[0]) + dn * Mx4
                d = det_modp(X, p)
                a = Fr(s0 * s0) * a5 + y0 * y0 * ETA4[r]; b = Fr(s0 * s0) * b9
                PP = a + b; m = Fr(1, 4 * kap); W = 3789 * a + 4005 * b
                val = PP ** 832 * (PP ** 2 + 4 * m * m * W) ** 64
                f = lambda q: int(q.numerator) % p * pow(int(q.denominator) % p, p - 2, p) % p
                exp = pow(144, 64, p) * f(val) % p * pow(4 * kap * dn, NV, p) % p
                print('  V6 chiral s=%+d eps_C=%+d: det(sigma + m M) = 144^64 (P.P)^832 [(P.P)^2 + 4 m^2 W]^64 at a sample point mod p:' % (s, epsC), d == exp)
                assert d == exp
    # plain link: the factors (198^2 m^2 - P.P)^(3*64) (210^2 m^2 - P.P)^(7*64) divide: test singularity on the shells
    Mx4 = Mop(sp, T_plain4(sp), 1)
    An, dn = op.A_nu
    # choose P = y theta^r with y^2 eta_r = 198^2 m^2 : y = 198 m (needs eta_r = +1) -> side T only, kappa with m = 1/4kappa: y = 198/(4 kappa)
    if ETA4[r] == 1:
        for mu, mult in ((198, 3 * 64), (210, 7 * 64)):
            X = mu * dn * op.B[0] + dn * Mx4          # 4 kappa (y B + m M), y = mu/(4 kappa)
            rk = rank_modp(X, P1)
            print('  V6 plain link, P = (%d m) theta^0: corank of sigma(P) + m M mod p = %d (phase673: shell %d^2 m^2 has multiplicity %d; cofactor may add)' % (mu, NV - rk, mu, mult))
print('time %.1f s' % (time.time() - t0))
