#!/usr/bin/env python3
"""VERIFIER g_k0: assemble K0 = C_s + kappa G + (1/3) D^2c3(T~) exactly at the dyadic point T~, per member; closure; inertias;
kernel compression; path argument; float exponents.
usage: g_k0.py side h3tag r_num r_den kappa [jacobi sectors e.g. 3,0]"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.linalg as sla
import vlib, geo, cert672
from vlib import SECN
side, tag = sys.argv[1], sys.argv[2]; r = Fr(int(sys.argv[3]), int(sys.argv[4])); kappa = Fr(sys.argv[5])
jac = [int(x) for x in sys.argv[6].split(',')] if len(sys.argv) > 6 and sys.argv[6] != '-' else []
noT = (tag == 'zero')
t0 = time.time()
def P(*a):
    print(' '.join(str(z) for z in a)); sys.stdout.flush()
d = vlib.load(side); sec = d['sec']; par = d['par']; n = len(sec); Gi = d['Gi'].astype(object)
rT = vlib.rT_of(side, r)
P('=== K0, side %s, point %s, member r = %s (rT = %s), kappa = %s' % (side, tag, r, rT, kappa))
st = pickle.load(open(vlib.W + 'struct_%s.pkl' % side, 'rb'))[r]
A, dA, Cs, dCs = st['A'], st['dA'], st['Cs'], st['dCs']
if noT:
    Hn = np.zeros((n, n), dtype=object); Hd = 1
else:
    h = np.load(vlib.W + 'h3_%s_%s_0.npz' % (side, tag)); cols = h['cols']; bits = int(h['bits'])
    def full(F):
        M = np.zeros((n, n)); M[:, cols] = F; return M
    parts = []
    for (X, Y, nm) in ((h['FX0'], h['FY0'], 'E3A'), (h['FXO'], h['FYO'], 'Top^')):
        FX = full(X); FY = full(Y); H = FX + FX.T + FY
        sy = np.abs(H - H.T).max()
        Dn = None
        for cand in (1, 2, 3, 4, 6, 8, 12, 16, 24, 36, 48, 72, 96, 144, 288, 576, 1152, 2304, 3456, 6912, 13824, 27648):
            S = H * (cand * 2.0 ** bits); dev = np.abs(S - np.rint(S)).max()
            if dev < 2e-3: Dn = cand; break
        assert Dn is not None, 'no denominator found'
        S = H * (Dn * 2.0 ** bits); Hi = np.rint(S)
        assert np.abs(Hi).max() < 2.0 ** 52
        P('  part %s: symmetric dev %.1e ; denominator %d x 2^%d: max deviation from integers %.2e ; max |integer| 2^%.1f ; At(T;s,t) alone symmetric dev %.1e' % (
            nm, sy, Dn, bits, dev, math.log2(max(np.abs(Hi).max(), 1)), np.abs(FY - FY.T).max()))
        Ho = np.array([[int(v) for v in row] for row in Hi], dtype=object)
        assert (Ho == Ho.T).all()
        parts.append((Ho, Dn * 2 ** bits))
    (H0, D0), (H1, D1) = parts
    Hd = D0 * D1 // math.gcd(D0, D1) * rT.denominator
    Hn = H0 * (Hd // D0) + H1 * int(rT * Hd / D1)
    # closure and parity
    off = lambda M, lab: int(np.count_nonzero((M != 0) & (lab[:, None] != lab[None, :])))
    P('  D^2c3(T~) for this member: non-zero entries %d ; coupling different sectors: %d ; coupling even to odd Clifford degree: %d ; E3A part alone: sectors %d, parity %d ; Top^ part alone: sectors %d, parity %d' % (
        int(np.count_nonzero(Hn)), off(Hn, sec), off(Hn, par), off(H0, sec), off(H0, par), off(H1, sec), off(H1, par)))
# K0 = Cs/dCs + kappa G + Hn/(3 Hd)
Den = dCs * 3 * Hd * kappa.denominator
Den = Den // math.gcd(math.gcd(Den // dCs, Den // (3 * Hd)), Den // kappa.denominator) if False else Den
K0 = Cs * (Den // dCs) + Gi * int(kappa * Den) + Hn * (Den // (3 * Hd))
Malg = Gi * int(kappa * Den) + Hn * (Den // (3 * Hd))        # the algebraic part G(kappa + dN/3) (x Den)
res = {}
for s in range(4):
    ix = st[s]['ix']; ns = len(ix); Z = st[s]['Z']; rk = st[s]['rk']
    Ks = K0[np.ix_(ix, ix)]; Gs = Gi[np.ix_(ix, ix)]; As = A[np.ix_(ix, ix)]
    c_ = vlib.reduce_content(Ks); Ks = Ks // c_ if c_ > 1 else Ks
    bitsK = max(int(x).bit_length() for x in Ks.ravel())
    pf = vlib.inertia_float(Ks)
    pc = cert672.inertia_cert(Ks)
    P('--- sector %s dim %d: K0 integer entries up to %d bits ; inertia [float eig] %s (min|ev|/max|ev| scaled %.2e/%.2e) ; [exact certificate] (%d,%d) ok=%s' % (SECN[s], ns, bitsK, pf[:2], pf[2], pf[3], pc[0], pc[1], pc[2]))
    # compression of the algebraic part and of K0 to ker A_nu: nonsingular (mod p => exact statement)
    p = vlib.P1; Zp = vlib.to_mod(Z, p)
    Mz = geo.mm_modp(geo.mm_modp(Zp.T.copy(), vlib.to_mod(Malg[np.ix_(ix, ix)], p), p), Zp, p)
    Kz = geo.mm_modp(geo.mm_modp(Zp.T.copy(), vlib.to_mod(Ks, p), p), Zp, p)
    rkM = geo.rank_modp(Mz, p); rkK = geo.rank_modp(Kz, p)
    P('    compression to ker A_nu (dim %d): rank of algebraic part G(kappa+dN/3) mod p = %d ; rank of K0 = %d  => non-singular: %s' % (Z.shape[1], rkM, rkK, rkM == Z.shape[1]))
    # kernel inertia through the bordered matrix [[K, R^t],[R, 0]], R = rank-many independent rows of A_nu
    _, piv = geo.rref_modp(vlib.to_mod(As.T, p), p); assert len(piv) == rk
    R = As[piv, :]
    cR = vlib.reduce_content(R); R = R // cR if cR > 1 else R
    def bordered(Kx):
        M = np.zeros((ns + rk, ns + rk), dtype=object); M[:ns, :ns] = Kx; M[:ns, ns:] = R.T; M[ns:, :ns] = R; return M
    Mb = bordered(Ks); bc = cert672.inertia_cert(Mb); bf = vlib.inertia_float(Mb)
    kin = (bc[0] - rk, bc[1] - rk)
    P('    K0 on ker A_nu: inertia [exact certificate on the bordered matrix, minus (rank,rank)] (%d,%d) ok=%s ; [float] (%d,%d) ; index of the dynamical part: (%d,%d)   N = %d' % (
        kin[0], kin[1], bc[2], bf[0] - rk, bf[1] - rk, pc[0] - kin[0], pc[1] - kin[1], rk))
    # the pairing alone
    gc = cert672.inertia_cert(Gs); gb = cert672.inertia_cert(bordered(Gs))
    P('    pairing G alone: inertia (%d,%d) ok=%s ; on ker A_nu (%d,%d) ok=%s ; difference (%d,%d)' % (gc[0], gc[1], gc[2], gb[0] - rk, gb[1] - rk, gb[2], gc[0] - gb[0] + rk, gc[1] - gb[1] + rk))
    # path K(lam) = kappa G + lam (K0 - kappa G): singular for lam in (0,1] iff G^-1 (K0 - kappa G) has a real eigenvalue <= -kappa
    Gf = Gs.astype(np.float64); Kf = Ks.astype(np.float64) * (c_ / float(Den)); Mf = Kf - float(kappa) * Gf
    mu = np.linalg.eigvals(np.linalg.solve(Gf, Mf))
    P('    [float] spectrum of G^-1 (C_s + G dN/3): spectral radius %.3f against kappa = %s ; so K0(lam) = kappa G + lam(...) is non-singular on [0,1]: %s' % (np.abs(mu).max(), kappa, np.abs(mu).max() < float(kappa)))
    # same on the kernel (orthonormal float kernel basis)
    Af = As.astype(np.float64); U, sv, Vt = np.linalg.svd(Af); Q = Vt[rk:].T
    Gq = Q.T @ Gf @ Q; Mq = Q.T @ Mf @ Q
    muq = np.linalg.eigvals(np.linalg.solve(Gq, Mq))
    P('    [float] kernel: singular value gap of A_nu %.2e / %.2e ; inertia of G on ker by orthonormal basis (%d,%d) ; spectral radius of (G_zz)^-1 (compressed non-kappa part) %.3f' % (
        sv[rk - 1], sv[rk] if rk < ns else 0.0, int((np.linalg.eigvalsh(Gq) > 0).sum()), int((np.linalg.eigvalsh(Gq) < 0).sum()), np.abs(muq).max()))
    # float exponents: (s A + K0) v = 0
    Aff = Af / dA
    dsc = 1.0 / np.sqrt(np.abs(np.diag(Kf))); K0s = Kf * dsc[:, None] * dsc[None, :]; Asc = Aff * dsc[:, None] * dsc[None, :]
    th, V = sla.eig(-np.linalg.solve(K0s, Asc))
    idx = np.argsort(-np.abs(th))[:rk]; sv_ = 1.0 / th[idx]; Vv = V[:, idx]
    a_ = np.abs(sv_); osc = np.abs(sv_.real) < 1e-7 * a_; rea = np.abs(sv_.imag) < 1e-7 * a_
    flux = np.real(np.einsum('ij,ij->j', Vv.conj(), (1j * Asc) @ Vv)); ks = np.sign(sv_.imag[osc] * flux[osc])
    srt = np.sort(np.abs(th))[::-1]
    P('    [FLOAT] exponents s~ at xi -> 0 (sig~ = 0): %d ; purely imaginary (oscillatory) %d (sign(w x flux) + %d, - %d) ; real %d ; complex %d ; gap |th|_N/|th|_(N+1) %.1e ; min/max |s~| %.3f / %.3f' % (
        rk, int(osc.sum()), int((ks > 0).sum()), int((ks < 0).sum()), int(rea.sum()), int((~osc & ~rea).sum()), srt[rk - 1] / max(srt[rk] if rk < ns else 1e-300, 1e-300), a_.min(), a_.max()))
    res[s] = dict(K=Ks, cert=pc[:3], kin=kin, sv=sv_)
    if s in jac:
        t1 = time.time(); ji = vlib.inertia_jacobi_fast(Ks, log=P)
        P('    [OWN EXACT: Jacobi rule on exact leading principal minors] inertia of K0: %s   (%.0fs)' % (str(ji), time.time() - t1))
pickle.dump(res, open(vlib.W + 'k0_%s_%s_r%s_%s.pkl' % (side, tag, r.numerator, r.denominator), 'wb'))
P('done %.0fs' % (time.time() - t0))
