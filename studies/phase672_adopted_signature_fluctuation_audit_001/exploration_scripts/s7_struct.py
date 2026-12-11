#!/usr/bin/env python3
"""x673 S7: base-momentum (little-group scalar) sector, 3904 dims per side, lambda = 1/2, for the scalar-algebraic-term pencil
      P(s~, sig~, om) = s~ A_nu + sig~ A_I + i om B + C_s + kappa G        (forms; G = u-type Gram of the sector)
which is (exactly, by the conjugation t -> t Om^ and the grade involution) the reduced operator of the commutator member E3C at T = 0.
(a) N_lead = rank A_nu, exact kernel, compressions of B, C_s, G to ker A_nu  -> index, number of exponents, finite singular point (C1);
(b) K1/I1 regularity at rational points mod two primes; (c) exact inertia certificates of G and of K0 = C_s + kappa G;
(d) FLOAT cross-check (labelled): exponents at xi -> 0 (mu = 0) for kappa in a sample; classification and Krein signs.
usage: s7_struct.py side"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.linalg as sla
import geo, seclib
from geo import P1, P2
side = sys.argv[1]; eps = int(sys.argv[2]) if len(sys.argv) > 2 else 1; t0 = time.time()
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
exec(open('/tmp/claude-1000/s/072839315055/scratchpad/x668/s5_struct.py').read().split("store = {}")[0].split("PR = P1 * P2")[1].join(["PR = P1 * P2", ""]) if False else "")
PR = P1 * P2
def crt2(a1, a2):
    inv = pow(P1, P2 - 2, P2)
    return (a1 + P1 * (((a2 - a1) * inv) % P2)) % PR
def ratrec_big(a, m):
    a %= m
    if a == 0: return Fr(0)
    Bd = math.isqrt(m // 2); r0, r1 = m, a; s0, s1 = 0, 1
    while r1 > Bd:
        q = r0 // r1; r0, r1 = r1, r0 - q * r1; s0, s1 = s1, s0 - q * s1
    if s1 == 0 or abs(s1) > Bd: return None
    if s1 < 0: r1, s1 = -r1, -s1
    if math.gcd(r1, s1) != 1: return None
    return Fr(r1, s1)
def exact_kernel(M):
    b1, piv1 = geo.nullspace_modp(M, P1); b2, piv2 = geo.nullspace_modp(M, P2)
    if piv1 != piv2 or b1.shape != b2.shape: return None, 'pivot mismatch'
    vecs = []; Mo = M.astype(object)
    for v1, v2 in zip(b1, b2):
        fr = []
        for x1, x2 in zip(v1, v2):
            q = ratrec_big(crt2(int(x1), int(x2)), PR)
            if q is None: return None, 'reconstruction failed'
            fr.append(q)
        d = 1
        for z in fr: d = d * z.denominator // math.gcd(d, z.denominator)
        vi = np.array([int(z * d) for z in fr], dtype=object)
        if any(x != 0 for x in Mo.dot(vi)): return None, 'verification failed'
        vecs.append(vi)
    return vecs, 'ok'
def rank_obj(M, p):
    return geo.rank_modp(np.array([[int(x) % p for x in r] for r in M], dtype=np.int64), p) if M.size else 0
P('eps = %+d' % eps); P('=== x673 S7 base-momentum sector, side %s, lambda 1/2, scalar algebraic term kappa (commutator member at T = 0)' % side)
KAPS = [Fr(1), Fr(5), Fr(100)]
Ntot = 0; ntot = 0
for s_ in range(4):
    S = seclib.Sec(side, eps, s_, 'II'); E, O = S.E, S.O; ne, no = len(E), len(O); n = S.n; ntot += n
    Aeo = S.An[np.ix_(E, O)]; Beo = S.Bn[np.ix_(E, O)]; Ceo = S.Csn[np.ix_(E, O)]
    assert not S.An[np.ix_(E, E)].any() and not S.An[np.ix_(O, O)].any() and not S.G[np.ix_(E, O)].any()
    rA = [geo.rank_modp(Aeo, p) for p in (P1, P2)]; rB = [geo.rank_modp(Beo, p) for p in (P1, P2)]
    P('--- sector %s : dim %d (even %d, odd %d)' % (S.name, n, ne, no))
    Zo, st1 = exact_kernel(Aeo); Ze, st2 = exact_kernel(Aeo.T.copy())
    assert Zo is not None and Ze is not None, (st1, st2)
    Zo_ = np.array(Zo, dtype=object).T if Zo else np.zeros((no, 0), dtype=object); Ze_ = np.array(Ze, dtype=object).T if Ze else np.zeros((ne, 0), dtype=object)
    Nl = 2 * rA[0]
    exactN = (Ze_.shape[1] + Zo_.shape[1] == n - Nl)
    Bzz = Ze_.T.dot(Beo.astype(object)).dot(Zo_); Czz = Ze_.T.dot(Ceo.astype(object)).dot(Zo_)
    Gee = Ze_.T.dot(S.G[np.ix_(E, E)].astype(object)).dot(Ze_); Goo = Zo_.T.dot(S.G[np.ix_(O, O)].astype(object)).dot(Zo_)
    rG = [(rank_obj(Gee, p), rank_obj(Goo, p)) for p in (P1, P2)]
    P('    (a) rank A_nu = 2 x %s (mod P1, P2); exact verified kernel of complementary dimension %d + %d: rank A_nu = %d EXACT: %s ; rank B = 2 x %s' % (rA, Ze_.shape[1], Zo_.shape[1], Nl, exactN, rB))
    P('        compressions to ker A_nu: B_zz = 0: %s ; C_s,zz = 0: %s ; G_zz (even block %d, odd block %d) ranks mod P1,P2: %s  -> G_zz nonsingular: %s' % (
        not Bzz.any(), not Czz.any(), Ze_.shape[1], Zo_.shape[1], rG, rG[0] == (Ze_.shape[1], Zo_.shape[1])))
    idx1 = (not Bzz.any()) and (not Czz.any()) and rG[0] == (Ze_.shape[1], Zo_.shape[1])
    P('        => %s' % ('index 1 for EVERY kappa != 0; number of exponents N = rank A_nu = %d at every om; coefficient of s^N = det(kappa G_zz) x const, independent of om: NO finite singular point (C1 fails)' % Nl if idx1 else 'index > 1 or om-dependent leading coefficient: see ranks'))
    Ntot += Nl
    # (b) regularity
    ranks = []
    for (st, sgt, om, kap) in ((Fr(3, 7), Fr(2, 5), Fr(5, 3), Fr(1)), (Fr(-11, 4), Fr(1, 3), Fr(7, 2), Fr(100)), (Fr(1, 9), Fr(0), Fr(2, 3), Fr(5))):
        rr = []
        for p in (P1, P2):
            fm = lambda q: seclib.frac_mod(q, p)
            M = ((S.An % p) * (fm(st) * pow(S.Ad, p - 2, p) % p) + (S.AIn % p) * (fm(sgt) * pow(S.AId, p - 2, p) % p) + (S.Csn % p) * fm(1 / S.Csd) + (S.G % p) * fm(kap)) % p
            rr.append(geo.rank_modp(seclib.real_form(S, M, fm(om) * pow(S.Bd, p - 2, p) % p, p), p))
        ranks.append(rr)
    P('    (b) I1: rank of the pencil at 3 rational points (mod P1, P2): %s of %d' % (ranks, n))
    # (c) inertia
    pg, ng, okg, mg = seclib.inertia_cert(S.G.astype(object))
    line = '    (c) exact inertia certificates: G (%d,%d)%s' % (pg, ng, '' if okg else ' [NO CERT]')
    for kap in KAPS:
        f = S.Csd.numerator * kap.denominator
        K0 = S.Csn.astype(object) * int(S.Csd.denominator * kap.denominator) + S.G.astype(object) * int(kap.numerator * S.Csd.numerator)   # = f * (Cs + kappa G), f > 0
        pk, nk, okk, mk = seclib.inertia_cert(K0)
        line += ' ; K0(kappa=%s) (%d,%d)%s' % (kap, pk, nk, '' if okk else ' [NO CERT]')
    P(line)
    # (d) float spectrum
    G = S.G.astype(float); A = S.An.astype(float) / S.Ad; Cs = S.Csn.astype(float) / float(S.Csd)
    for kap in KAPS:
        K0 = Cs + float(kap) * G
        d = 1.0 / np.sqrt(np.abs(np.diag(K0))); K0s = K0 * d[:, None] * d[None, :]; As = A * d[:, None] * d[None, :]
        th, V = sla.eig(-np.linalg.solve(K0s, As))
        idx = np.argsort(-np.abs(th))[:Nl]; sv = 1.0 / th[idx]; Vv = V[:, idx]
        a = np.abs(sv); osc = np.abs(sv.real) < 1e-6 * a; rea = np.abs(sv.imag) < 1e-6 * a
        flux = np.real(np.einsum('ij,ij->j', Vv.conj(), (1j * As) @ Vv)); ks = np.sign(sv.imag[osc] * flux[osc])
        P('    (d) [FLOAT] kappa = %s: %d exponents: oscillatory %d (Krein + %d, - %d), real %d, complex %d ; gap to the discarded eigenvalues: |th|_N / |th|_(N+1) = %.2e' % (
            kap, Nl, int(osc.sum()), int((ks > 0).sum()), int((ks < 0).sum()), int(rea.sum()), int((~osc & ~rea).sum()), np.sort(np.abs(th))[::-1][Nl - 1] / max(np.sort(np.abs(th))[::-1][Nl] if Nl < n else 1e-300, 1e-300)))
    P('    (%.0fs)' % (time.time() - t0))
P('N total = %d of %d' % (Ntot, ntot))
open('out_s7_struct_%s_eps%d.txt' % (side, eps), 'w').write('\n'.join(out) + '\n')
