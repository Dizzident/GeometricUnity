"""x675 s5: invariant forms on the multiplicity spaces U_j (side-S rational model): g_j(v,v') = v^T G E_-^(2j) v' (pairs the highest
with the lowest weight), flux form F_j = g_j A_nu; exact symmetry types and exact inertia; Hermiticity type of the pencil;
[float, labelled] Krein signs of the oscillatory exponents.   usage: s5_health.py <background> <kappa> """
import sys, os, time, pickle
from fractions import Fraction as Fr
import numpy as np
from core import *
from util import int_scale

t0 = time.time()
bg = sys.argv[1] if len(sys.argv) > 1 else 'control'; kap = Fr(sys.argv[2]) if len(sys.argv) > 2 else Fr(1)
epsC = int(os.environ.get('EPSC', '1'))
d = pickle.load(open('blocks_S.pkl', 'rb')); blocks = d['blocks']; wt = d['wt']; T = d['T']; EM = d['EM']
fm = pickle.load(open('forms.pkl', 'rb'))
idx = {}
for i, w in enumerate(wt): idx.setdefault(w, []).append(i)
mkey = {'control': None, 'chiral+': 'M4_s+1_e%+d' % epsC, 'chiral-': 'M4_s-1_e%+d' % epsC, 'plain': 'M4_plain_e%+d' % epsC}[bg]

def inertia(S):
    """exact inertia (pos, neg, zero) of a symmetric Fraction matrix by symmetric elimination with 1x1 / 2x2 pivots"""
    S = [[Fr(x) for x in r] for r in S]; n = len(S); act = list(range(n)); pos = neg = 0
    while act:
        p = next((i for i in act if S[i][i] != 0), None)
        if p is not None:
            d0 = S[p][p]
            if d0 > 0: pos += 1
            else: neg += 1
            act.remove(p)
            col = {i: S[i][p] for i in act if S[i][p] != 0}
            for i, ci in col.items():
                f = ci / d0
                for k, ck in col.items(): S[i][k] -= f * ck
        else:
            pq = next(((i, k) for i in act for k in act if i < k and S[i][k] != 0), None)
            if pq is None: return pos, neg, len(act)
            i0, k0 = pq; b = S[i0][k0]           # block [[0,b],[b,0]]: one + and one -
            pos += 1; neg += 1
            act.remove(i0); act.remove(k0)
            ci = {i: S[i][i0] for i in act if S[i][i0] != 0}; ck = {i: S[i][k0] for i in act if S[i][k0] != 0}
            # Schur complement: S - [ci ck] [[0,1/b],[1/b,0]] [ci ck]^T
            for i in set(ci) | set(ck):
                for k in set(ci) | set(ck):
                    S[i][k] -= (ci.get(i, 0) * ck.get(k, 0) + ck.get(i, 0) * ci.get(k, 0)) / b
    return pos, neg, 0

def symtype(X):
    Xt = X.T
    if (X == Xt).all(): return 1
    if (X == -Xt).all(): return -1
    return 0

for fi, f in enumerate(fm['forms']):
    if 3 not in f['shift']: continue
    al_nu, al_I = f['shift'][3]
    G = f['G']; eps = f['eps']
    Gp = imul(imul(T.T, G), T)                         # adapted basis
    print('\n=== form %d: eps = %+d (G sigma %s), G^T = %+d G, shift al_nu = %s, al_I = %s; background %s kappa %s eps_C %+d ==='
          % (fi, eps, 'symmetric' if eps == 1 else 'antisymmetric', f['symG'], al_nu, al_I, bg, kap, epsC))
    for j in sorted(blocks):
        b = blocks[j]; n = b['dim']; Ni = b['Ni']
        # lower 2j times
        L = Ni.copy(); w = j; den = 1
        for step in range(int(2 * j)):
            E = EM[0][np.ix_(idx[w - 1], idx[w])].astype(object)
            L = L.dot(E.T); den *= EM[1]; w = w - 1
        Gj = Gp[np.ix_(idx[j], idx[-j])].astype(object)
        gj = Ni.dot(Gj).dot(L.T)                         # integer; true form = gj/den (positive factor irrelevant)
        st = symtype(gj)
        A = b['A_nu']; Bm = b['B']
        Kt = b['K0'] - (al_nu / 2) * A - (al_I / 2) * b['A_I']
        if mkey: Kt = Kt + (Fr(1) / (4 * kap)) * b[mkey]
        gF = np.array([[Fr(int(x)) for x in r] for r in gj], dtype=object)
        FA = gF.dot(A); FB = gF.dot(Bm); FK = gF.dot(Kt)
        sA, sB, sK = symtype(FA), symtype(FB), symtype(FK)
        line = 'j = %s (dim %d): g_j^T = %+d g_j; (g A_nu)^T = %+d, (g B)^T = %+d, (g K~)^T = %+d' % (j, n, st, sA, sB, sK)
        herm = (sA != 0 and sB == sA and sK == -sA)
        line += ' ; Hermitian-type pencil (A, B same type, K~ opposite): %s' % herm
        if st == 1: line += ' ; inertia g_j = %s' % (inertia(gj),)
        if sA == 1: line += ' ; inertia of the flux form g A_nu = %s' % (inertia(FA),)
        elif sA == -1: line += ' ; flux form g A_nu antisymmetric (Hermitian form i g A_nu: signature (n/2, n/2) automatically)'
        print(line, '  [%.0f s]' % (time.time() - t0), flush=True)
        # float Krein signs of oscillatory exponents (labelled float)
        if herm:
            Af = np.array([[float(x) for x in r] for r in A]); Kf = np.array([[float(x) for x in r] for r in Kt]); Ff = np.array([[float(x) for x in r] for r in FA])
            ev, V = np.linalg.eig(-np.linalg.solve(Af, Kf))
            Hf = Ff if sA == 1 else 1j * Ff
            z = ev ** 2
            osc = [i for i in range(n) if abs(z[i].imag) < 1e-7 * max(1, abs(z[i])) and z[i].real < -1e-9]
            # cluster by eigenvalue, Hermitian form on each eigenspace
            sp_, sm_, s0_ = 0, 0, 0
            used = set()
            for i in osc:
                if i in used: continue
                cl = [k for k in osc if abs(ev[k] - ev[i]) < 1e-6 * max(1, abs(ev[i]))]
                used |= set(cl)
                Vc = V[:, cl]
                Hc = Vc.conj().T @ Hf @ Vc; Hc = (Hc + Hc.conj().T) / 2
                e = np.linalg.eigvalsh(Hc) * np.sign(ev[i].imag)
                sc_ = max(np.abs(e).max(), 1e-300)
                sp_ += int((e > 1e-8 * sc_).sum()); sm_ += int((e < -1e-8 * sc_).sum()); s0_ += int((np.abs(e) <= 1e-8 * sc_).sum())
            print('      [float] oscillatory exponents: %d of %d; sign(w) x flux: %d positive, %d negative, %d null' % (len(osc), n, sp_, sm_, s0_), flush=True)
print('time %.0f s' % (time.time() - t0))
