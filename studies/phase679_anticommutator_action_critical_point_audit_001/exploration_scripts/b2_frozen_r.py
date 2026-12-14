#!/usr/bin/env python3
"""x680 b2 (family version of b1; member O_r = (1 + r Om^) E3A, r = rn/rd; general formula (1/3) dN = (1/3)(N1 + N1^dag + N1')):
x680 b1: FROZEN pencil on the full fluctuation space V = m* (x) Cl (229376), member E3A, action-first Hessian, at the
LEADING-ORDER background T = -c/kappa (exact rational, degree one: T_a = (chat_a/(4 kappa)) gamma_a in the orthonormal (7,7) frame,
chat = 21 on the four horizontal legs and the trace leg, 15 on the nine traceless fibre legs).  THIS BACKGROUND IS NOT A CRITICAL
POINT (it differs from the certified one at relative order 1/kappa); fallback D5(1) of predictions_before_run.txt.
   E(p) = i sigma(p) + M_alg,  M_alg = kappa + (1/3) dN(T) = kappa + (2/3)(N1 + dmid) = kappa + B/(6 kappa),
   N1 t = E3A(T^t + t^T),  (dmid t)_j = -sum_{a != b} q_a q_b (T_a G_jab t_b - t_b G_jab T_a),  B := 4 kappa (N1 + dmid) (integer matrix).
Exact: integer operator identities (symmetry of P B, antisymmetry of P sigma). Ranks: modulo two primes (labelled). Spectra and inertias:
floating point per block (labelled), with the modular rank fixing the counts.
usage: b2_frozen_r.py kappa ndirs rn rd"""
import sys, time, pickle
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x673')
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp, scipy.linalg as sla
import full
from full import n, N, DIM, Q, CHAT, Acc, mlist, G3, lr, mono
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x672')
import core
kapq = Fr(sys.argv[1]); kap = float(kapq); ndirs = int(sys.argv[2]) if len(sys.argv) > 2 else 99; EQ = False; rn = int(sys.argv[3]); rd = int(sys.argv[4]); dB = 12 * rd
out = []
def P(*a):
    st = ' '.join(str(z) for z in a); print(st); out.append(st); sys.stdout.flush()
t0 = time.time()
P('=== x680 b2 frozen pencil, member O_r action-first Hessian at the leading-order background T = -c/kappa (NOT a critical point), kappa = %s' % kapq)
FULLM = full.FULL
pre = [(rd, 0)] + ([(rn, FULLM)] if rn else [])
P('member r = %d/%d : operator rd*O_r = (%d + %d Om^) E3A (Om^2 = %d), background 4 kappa rd T_a = chat_a (rd + rn Om^) gamma_a' % (rn, rd, rd, rn, int(full.cl.sign(FULLM, FULLM))))
Tl = [mlist(pre, [(CHAT[a], 1 << a)]) for a in range(n)]
full.Pm = lambda s_: pre
A4 = full.alg(1, -1, -1, chiral=True, Tlist=Tl); A4.eliminate_zeros()
def a4prime():
    """(N1' s)_b = - sum_{a != b, j != a,b} q_a q_j [ {T_j, M G_jab}, s_a ]"""
    A = Acc()
    for a in range(n):
        for b in range(n):
            if b == a: continue
            for j in range(n):
                if j in (a, b): continue
                f = Q[a] * Q[j]
                MG = mlist(pre, G3(j, a, b))
                K1 = mlist(Tl[j], MG); K2 = mlist(MG, Tl[j])
                acc = {}
                for c_, m_ in K1 + K2: acc[m_] = acc.get(m_, 0) + c_
                for m_, c_ in acc.items():
                    if c_ == 0: continue
                    A.add(b, a, m_, (-f * c_) * lr(m_, 0))
                    A.add(b, a, m_, (f * c_) * lr(0, m_))
    return A.matrix()
Ap = a4prime(); Ap.eliminate_zeros()
Gd = full.gram_gl(); Gs = sp.diags(Gd, dtype=np.int64, format='csr')
z = lambda M: M.nnz == 0 or not M.data.any()
Adag = (Gs @ A4.T @ Gs).tocsr()
B = (A4 + Adag + Ap).tocsr(); B.eliminate_zeros()
GB = (Gs @ B).tocsr(); GA = (Gs @ A4).tocsr(); GP_ = (Gs @ Ap).tocsr()
P('B = 4 kappa rd^2 (N1 + N1^dag + N1\'): nnz %d ; P N1\' symmetric: %s ; P B symmetric (exact): %s ; P N1 alone symmetric: %s  (%.0fs)' % (B.nnz, z(GP_ - GP_.T), z(GB - GB.T), z(GA - GA.T), time.time() - t0))
if rn == 0:
    def dmid4():
        A = Acc()
        for a in range(n):
            for b in range(n):
                if b == a: continue
                for j in range(n):
                    if j in (a, b): continue
                    f = Q[a] * Q[b]
                    (c3, m3), = G3(j, a, b)
                    ct, mt = Tl[a][0]
                    cm, mm = mono((ct, mt), (c3, m3)); A.add(j, b, mm, (-f * cm) * lr(mm, 0))
                    cm2, mm2 = mono((c3, m3), (ct, mt)); A.add(j, b, mm2, (f * cm2) * lr(0, mm2))
        return A.matrix()
    Dm = dmid4()
    P('VALIDATION at r = 0: N1 + N1^dag + N1\' == 2 (N1 + dmid) as integer matrices on all of V (the two independent constructions of the Hessian agree): %s' % z(B - 2 * (A4 + Dm)))
I = sp.identity(DIM, dtype=np.int64, format='csr')
dirs = [('e0 horizontal, u=+1', {0: 1}), ('e1 horizontal, u=-1', {1: 1}), ('I trace axis, u=-1', {13: 1}), ('S01 traceless fibre, u=-1', {4: 1}), ('S12 traceless fibre, u=+1', {7: 1}),
        ('e0+2 S12 mixed, u=+5', {0: 1, 7: 2}), ('null e0+e1', {0: 1, 1: 1})][:ndirs]
P1, P2 = full.P1, full.P2
def modrank(M, p): return len(core.rref_modp(M, p)[1]) if M.size else 0
res_all = {}
for name, pd in dirs:
    p = [pd.get(a, 0) for a in range(n)]; u = sum(Q[a] * p[a] ** 2 for a in range(n))
    S = full.symbol(p, -1, -1, pre)
    GS = (Gs @ S).tocsr()
    comps = full.sym9.components([S, B, I])
    shp = full.shapes_of(comps)
    assert all(len(r_) == len(c_) and np.array_equal(np.sort(r_), np.sort(c_)) for r_, c_ in comps)
    P('--- p = %s (g(p,p) = %d): P sigma antisymmetric (exact): %s ; blocks of the pencil: %d, sizes %s  (%.0fs)' % (name, u, z(GS + GS.T), len(comps), dict(sorted(shp.items())[-6:]), time.time() - t0))
    Sc = S.tocsr(); Bc = B.tocsr()
    rk_s = [0, 0]; kdim = 0; rk_c = {}; in_c = {}
    kaps = [kapq]
    shells = []          # (s^2 real part, imag, krein sign)
    nfin = 0; ncomplex = 0; maxblk = 0
    inP_ker = [0, 0]; compK = [0, 0, 0]; rkK = [0, 0]
    den = kapq.denominator; kn = kapq.numerator               # M_alg * 6 kappa = 6 kappa^2 + B ;  integer version: 6 kn^2 + den^2 B  (times 1/den^2)
    for bi, (r_, c_) in enumerate(comps):
        ix = np.sort(r_); mb_ = len(ix); maxblk = max(maxblk, mb_)
        Sb = Sc[ix][:, ix].toarray(); Bb = Bc[ix][:, ix].toarray(); g_ = Gd[ix]
        Mi = 12 * rd * rd * kn * kn * np.eye(mb_, dtype=np.int64) + den * den * Bb          # = 6 kappa * den^2 * M_alg
        Kb = g_[:, None] * Mi                                                     # P M_alg (symmetric), integer
        # kernel of sigma (mod p1) and compression
        for t_, pr in enumerate((P1, P2)):
            Sp = Sb % pr
            ker, piv, free = core.nullspace_modp(Sp, pr)
            rk_s[t_] += len(piv)
            if len(free):
                Kp = Kb % pr
                Cm = (ker % pr) @ Kp % pr
                Cm = Cm @ (ker.T % pr) % pr
                rkK[t_] += modrank(Cm, pr)
            if t_ == 0: kdim += len(free)
        # float: kernel basis, compression inertia; pencil spectrum
        Sf = Sb.astype(float); Kf = Kb.astype(float) / (dB * kap * den * den)
        uu, ss, vt = np.linalg.svd(Sf); rk = int((ss > 1e-9 * max(ss.max(), 1)).sum())
        Z = vt[rk:].T
        if Z.shape[1]:
            ev = np.linalg.eigvalsh(Z.T @ Kf @ Z); tol = 1e-8 * max(np.abs(ev).max(), 1)
            compK[0] += int((ev > tol).sum()); compK[1] += int((ev < -tol).sum()); compK[2] += int((np.abs(ev) <= tol).sum())
            evp = np.linalg.eigvalsh(Z.T @ (g_[:, None] * Z))
            inP_ker[0] += int((evp > 1e-9).sum()); inP_ker[1] += int((evp < -1e-9).sum())
        if rk:
            # Hermitian pencil K + s J, J = i P sigma ; eigenvalues s: (K) v = -s J v
            Jm = 1j * (g_[:, None] * Sf)
            w_, vr = sla.eig(Kf, -Jm)
            fin = np.isfinite(w_) & (np.abs(w_) < 1e7 * max(kap, 1))
            for s_, v in zip(w_[fin], vr[:, fin].T):
                nfin += 1
                kre = float(np.real(np.conj(v) @ Jm @ v)); nv = float(np.real(np.conj(v) @ v))
                shells.append((s_.real, s_.imag, kre / nv))
    sh = np.array(shells)
    tolc = 1e-6 * max(1.0, np.abs(sh[:, 0]).max()) if len(sh) else 0
    real = np.abs(sh[:, 1]) < tolc
    P('    rank sigma = %s [mod p1, p2] ; kernel %d ; largest block %d' % (rk_s, kdim, maxblk))
    P('    COMPRESSION of P M_alg to ker sigma: rank %s [mod p1, p2] of %d => kernel of the compression (hidden-constraint candidates) %d ; [float] inertia (+%d, -%d, 0:%d) ; inertia of P itself on ker sigma [float] (+%d, -%d)' % (
        rkK, kdim, kdim - rkK[0], compK[0], compK[1], compK[2], inP_ker[0], inP_ker[1]))
    P('    [float] frozen pencil: finite eigenvalues s (p = s p^): %d (rank sigma %d: index one iff equal) ; real %d ; non-real %d' % (nfin, rk_s[0], int(real.sum()), int((~real).sum())))
    if real.sum():
        sr = sh[real]; s2 = np.round(sr[:, 0] ** 2 * u, 5)          # shell value of g(p,p) = u s^2
        vals, inv = np.unique(np.round(sr[:, 0] ** 2 * (u if u else 1) / kap ** 2, 6), return_inverse=True)
        lines = []
        for vi, v in enumerate(vals):
            sel_ = inv == vi; kpos = int(((sr[sel_, 2] > 0) & (sr[sel_, 0] > 0)).sum()); kneg = int(((sr[sel_, 2] < 0) & (sr[sel_, 0] > 0)).sum())
            lines.append((float(v), int(sel_.sum()), kpos, kneg))
        P('    [float] distinct real shells g(p,p)/kappa^2 (rounded 1e-6): %d ; with both Krein signs (among s > 0): %d ; with one sign only: %d ; sign of g(p,p) on shells: positive %d, negative %d' % (
            len(lines), sum(1 for l in lines if l[2] and l[3]), sum(1 for l in lines if not (l[2] and l[3])), sum(1 for l in lines if l[0] > 0), sum(1 for l in lines if l[0] < 0)))
        big = sorted(lines, key=lambda l: -l[1])[:10]
        P('    [float] ten most populated shells (g(p,p)/kappa^2, multiplicity incl. both signs of s, Krein + , Krein -): %s' % [(l[0], l[1], l[2], l[3]) for l in big])
        P('    [float] range of shell values g(p,p)/kappa^2: [%.6f, %.6f]' % (min(l[0] for l in lines), max(l[0] for l in lines)))
    if (~real).sum():
        sc_ = sh[~real]; P('    [float] non-real s: max |Im s|/kappa %.4f ; sample %s' % (np.abs(sc_[:, 1]).max() / kap, [(round(a_, 3), round(b_, 3)) for a_, b_, _ in sc_[:4]]))
    res_all[name] = dict(u=u, rk_s=rk_s, kdim=kdim, rkK=rkK, compK=compK, shells=sh)
    P('    (%.0fs)' % (time.time() - t0))
pickle.dump(res_all, open('/tmp/claude-1000/s/072839315055/scratchpad/x680/frozen_%s.pkl' % str(kapq).replace('/', '_'), 'wb'))
open('/tmp/claude-1000/s/072839315055/scratchpad/x680/out_b1_frozen_%s.txt' % str(kapq).replace('/', '_'), 'w').write('\n'.join(out) + '\n')
P('done %.0fs' % (time.time() - t0))
