#!/usr/bin/env python3
"""x671 M2: exact integer basis of the real multiplicity space U_l = Hom_stab(D_l, V), realised as the zero-weight slice
      U_l = { v in V : rho(K_c) v = 0 , Cas v = -l(l+1) v },  Cas = sum_{i<j<3} eta_i eta_j rho(K_ij)^2 ,
K_c = K_01 (side T) / K_12 (side S) the compact Cartan generator.  Blocks as x668/s1_inv.py.
Every vector verified EXACTLY in integers (K_c v = 0 and (Cas + l(l+1)) v = 0); count compared with the character count.
usage: m2_basis.py side l"""
import sys, time, math, pickle
import numpy as np, scipy.sparse as sp
import cl, geo
from cl import NAX, NM, DIM, POP, JJ
t0 = time.time(); side = sys.argv[1]; l = int(sys.argv[2]); out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
G = geo.Geom(side); g = G.g; eta = G.eta
Kint = [geo.int_scaled(A) for A in G.K]; rhoK = [geo.rho_sparse(A) for A, D in Kint]; KD = [D for A, D in Kint]
P('=== x671 M2 side %s l=%d ; K denominators %s' % (side, l, KD))
DD = 1
for k in (0, 1, 3): DD = DD * KD[k] // math.gcd(DD, KD[k])
Cas = None
for k, (i, j) in ((0, (0, 1)), (1, (0, 2)), (3, (1, 2))):
    t = (rhoK[k] @ rhoK[k]) * (eta[i] * eta[j] * (DD // KD[k]) ** 2)
    Cas = t if Cas is None else Cas + t
CasL = (Cas + sp.identity(DIM, dtype=np.int64, format='csr') * (l * (l + 1) * DD * DD)).tocsr()   # DD^2 (Cas + l(l+1))
kc = 0 if side == 'T' else 3
Kc = rhoK[kc]
piece = np.array(G.piece)
wJ = np.zeros(NM, dtype=np.int64); pd = np.zeros((6, NM), dtype=np.int64)
for a in range(NAX):
    bit = (JJ >> a) & 1; wJ ^= bit * G.w[a]; pd[piece[a]] += bit
key_J = np.zeros(NM, dtype=np.int64)
for q in range(6): key_J = key_J * 6 + pd[q]
w = np.concatenate([wJ ^ G.w[b] for b in range(NAX)])
key = np.concatenate([(key_J * 6 + piece[b]) for b in range(NAX)]) * 16 + w
vdeg = cl.vdeg(); b012 = w & 7
# zero-weight vector of D_l w.r.t. the Cartan axis a_c (T: axis 2, S: axis 0): even under the pi-rotation about a_c,
# parity (-1)^l under a pi-rotation about a perpendicular axis.
if side == 'T': good = ((0, 7) if l % 2 == 0 else (4, 3))       # bits (b0,b1,b2): b0=b1 ; b1+b2 = l mod 2
else: good = ((0, 7) if l % 2 == 0 else (1, 6))                 # b1=b2 ; b0+b1 = l mod 2
allowed = (b012 == good[0]) | (b012 == good[1])
cand = np.nonzero(allowed)[0]
order = cand[np.argsort(key[cand], kind='stable')]
ks = key[order]; bounds = np.nonzero(np.diff(ks))[0] + 1
blocks_ = np.split(order, bounds)
P('candidate classes (bits of indices 0,1,2): %s ; dim %d ; blocks %d ; largest %d' % (good, len(cand), len(blocks_), max(len(b) for b in blocks_)))
gens = [Kc.tocsc(), CasL.tocsc()]; ver = [Kc.tocsr(), CasL.tocsr()]
inv_cols = []; inv_rows = []; inv_data = []; ninv = 0; ub = 0; fails = 0; lab_deg = []; lab_w = []; mxe = 0
for cols in blocks_:
    mats = []
    for Kcsc in gens:
        sub = Kcsc[:, cols].tocoo()
        if sub.nnz == 0: continue
        ur, inv = np.unique(sub.row, return_inverse=True)
        Dm = np.zeros((len(ur), len(cols)), dtype=np.int64); np.add.at(Dm, (inv, sub.col), sub.data % geo.P1); mats.append(Dm % geo.P1)
    basis, piv = geo.nullspace_modp(np.vstack(mats)) if mats else (np.eye(len(cols), dtype=np.int64), [])
    ub += basis.shape[0]
    for v in basis:
        fr = [geo.ratrec(int(z)) for z in v]
        if any(z is None for z in fr): fails += 1; continue
        d = 1
        for z in fr: d = d * z.denominator // math.gcd(d, z.denominator)
        vl = [int(z * d) for z in fr]; gcd_ = 0
        for z in vl: gcd_ = math.gcd(gcd_, z)
        vl = [z // gcd_ for z in vl]
        if max(abs(z) for z in vl) > 10 ** 6: fails += 1; continue
        vi = np.array(vl, dtype=np.int64); mxe = max(mxe, int(np.abs(vi).max()))
        full = np.zeros(DIM, dtype=np.int64); full[cols] = vi
        if any((m @ full).any() for m in ver): fails += 1; continue
        nz = np.nonzero(vi)[0]
        inv_rows.append(cols[nz]); inv_cols.append(np.full(len(nz), ninv)); inv_data.append(vi[nz]); ninv += 1
        lab_deg.append(int(vdeg[cols[0]])); lab_w.append(int(w[cols[0]]))
T = sp.csc_matrix((np.concatenate(inv_data), (np.concatenate(inv_rows), np.concatenate(inv_cols))), shape=(DIM, ninv), dtype=np.int64)
lab_deg = np.array(lab_deg); lab_w = np.array(lab_w)
P('kernel dim mod p (upper bound) %d ; exactly verified %d ; failures %d ; max |entry| %d ; nnz %d (%.1fs)' % (ub, ninv, fails, mxe, T.nnz, time.time() - t0))
P('by Clifford degree:', [int(np.count_nonzero(lab_deg == k)) for k in range(15)])
kp = np.array([0 if d % 4 in (1, 2) else 1 for d in lab_deg]); par3 = np.array([bin(x & 7).count('1') & 1 for x in lab_w]); t3 = (lab_w >> 3) & 1
for kk in (0, 1):
    for q in (0, 1):
        sel = (kp == kk) & (par3 == q)
        P('   sector (%s,P%s): %d [index-3 even %d, odd %d]' % ('kp'[kk], '+-'[q], sel.sum(), (sel & (t3 == 0)).sum(), (sel & (t3 == 1)).sum()))
pickle.dump(dict(T=T, deg=lab_deg, w=lab_w, g=g, side=side, l=l), open('basis_%s_l%d.pkl' % (side, l), 'wb'))
open('out_m2_basis_%s_l%d.txt' % (side, l), 'w').write('\n'.join(out) + '\n')
