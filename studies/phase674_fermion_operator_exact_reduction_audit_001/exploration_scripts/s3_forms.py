"""x675 s3: invariant bilinear forms G on V_F with G sigma(theta) all symmetric (eps=+1) or all antisymmetric (eps=-1);
unitary shift; symmetry type of the zeroth-order terms.  Exact integers.  Saves forms.pkl."""
import sys, time, pickle, random
from fractions import Fraction as Fr
import numpy as np, sympy
from core import *

t0 = time.time()
geo = Geom(); sp = Spin(1)
sig = [sigma_unit(sp, a) for a in range(14)]
Cs = {+1: sp.find_C(+1), -1: sp.find_C(-1)}
print('C_+ exists:', Cs[1] is not None, ' C_- exists:', Cs[-1] is not None)
for sg, Cm in Cs.items():
    print('  C_%+d: C^T = %+d C ; C Om = %+d Om^T C' % (sg, 1 if np.array_equal(Cm.T, Cm) else (-1 if np.array_equal(Cm.T, -Cm) else 0),
                                                   1 if np.array_equal(Cm @ sp.Om, sp.Om.T @ Cm) else -1))
cands = []; cnames = []
n = NS
for sg, Cm in Cs.items():
    G = np.zeros((NV, NV), dtype=np.int64); G[14 * n:, 14 * n:] = Cm; cands.append(G); cnames.append('nu.nu C%+d' % sg)
    G = np.zeros((NV, NV), dtype=np.int64)
    for a in range(14): G[a * n:(a + 1) * n, a * n:(a + 1) * n] = ETAF[a] * Cm
    cands.append(G); cnames.append('zeta.zeta eta C%+d' % sg)
    G = np.zeros((NV, NV), dtype=np.int64)
    for a in range(14):
        for b in range(14): G[a * n:(a + 1) * n, b * n:(b + 1) * n] = sp.Gup[a].T @ Cm @ sp.Gup[b]
    cands.append(G); cnames.append('(g.zeta)(g.zeta) C%+d' % sg)
    G = np.zeros((NV, NV), dtype=np.int64)
    for a in range(14): G[a * n:(a + 1) * n, 14 * n:] = sp.Gup[a].T @ Cm
    cands.append(G); cnames.append('(g.zeta) nu C%+d' % sg)
    G = np.zeros((NV, NV), dtype=np.int64)
    for a in range(14): G[14 * n:, a * n:(a + 1) * n] = Cm @ sp.Gup[a]
    cands.append(G); cnames.append('nu (g.zeta) C%+d' % sg)
# invariance of the candidates under so(7,7) (sample of generators)
ok = True
for (c, d) in ((0, 1), (2, 5), (3, 13), (8, 9), (1, 12)):
    A = [[Fr(0)] * 14 for _ in range(14)]
    A[c][d] = Fr(1); A[d][c] = Fr(-ETAF[c] * ETAF[d])
    R, D = rho(sp, A)
    for G in cands:
        if (imul(R.T, G) + imul(G, R)).any(): ok = False
print('all 10 candidate forms are so(7,7)-invariant (5 generators tested):', ok); assert ok

random.seed(5)
import gc
sols = {}
for eps in (1, -1):
    rows = []
    for a in range(14):
        Dk = []
        for G in cands:
            X = imul(G, sig[a]); Dk.append(X - eps * X.T); del X
        nzmask = np.zeros((NV, NV), dtype=bool)
        for k in range(10): nzmask |= (Dk[k] != 0)
        pos = np.argwhere(nzmask)
        if len(pos):
            for t in random.sample(range(len(pos)), min(400, len(pos))):
                i, j = pos[t]; rows.append([int(Dk[k][i, j]) for k in range(10)])
        del Dk, nzmask, pos; gc.collect()
    Mx = sympy.Matrix(rows) if rows else sympy.zeros(1, 10)
    ns = Mx.nullspace()
    good = []
    for v in ns:
        v = v * sympy.ilcm(*[x.q for x in v])
        x = [int(t) for t in v]
        G = sum(x[k] * cands[k] for k in range(10))
        for a in range(14):
            X = imul(G, sig[a])
            assert np.array_equal(X, eps * X.T), 'sampled nullvector fails the full test'
            del X
        del G; gc.collect()
        good.append(x)
    sols[eps] = good
    print('eps = %+d (G sigma %s): solution space dimension %d' % (eps, 'symmetric' if eps == 1 else 'antisymmetric', len(good)))
    for x in good: print('    G =', ' + '.join('%d [%s]' % (x[k], cnames[k]) for k in range(10) if x[k]))
del sig; gc.collect()
OPS = {}
for r in (3, 0):
    op = Ops(geo, sp, r)
    OPS[r] = dict(K0=op.K0, A_nu=op.A_nu, A_I=op.A_I, B=op.B)
    del op; gc.collect()
MT = {('chiral', s, e): Mop(sp, T_chiral4(sp, s), e) for s in (1, -1) for e in (1, -1)}
MT.update({('plain', 0, e): Mop(sp, T_plain4(sp), e) for e in (1, -1)})

out = {'cnames': cnames, 'sols': sols, 'forms': []}
for eps in (1, -1):
    for x in sols[eps]:
        G = sum(x[k] * cands[k] for k in range(10))
        symG = 1 if np.array_equal(G, G.T) else (-1 if np.array_equal(G, -G.T) else 0)
        rk_note = ''
        print('\nFORM eps=%+d x=%s : G^T = %+d G ; nondegenerate (float det != 0): %s' % (eps, x, symG, abs(np.linalg.slogdet(G.astype(float))[0]) == 1))
        rec = {'eps': eps, 'x': x, 'symG': symG, 'G': G, 'shift': {}, 'Msym': {}}
        for r in (3, 0):
            class _O: pass
            op = _O(); op.__dict__.update(OPS[r])
            K0, dK = op.K0
            GK = imul(G, K0)
            Wr = GK + eps * GK.T                      # 2 dK x wrong-symmetry part
            GA = imul(G, op.A_nu[0]); GI = imul(G, op.A_I[0])   # denominators op.A_nu[1], op.A_I[1]
            # solve Wr/dK = al_nu GA/dnu + al_I GI/dI   (al = 2 x (al/2))
            pos = np.argwhere((GA != 0) | (GI != 0) | (Wr != 0))
            sel = [pos[t] for t in random.sample(range(len(pos)), min(300, len(pos)))]
            Mx = sympy.Matrix([[sympy.Rational(int(GA[i, j]), op.A_nu[1]), sympy.Rational(int(GI[i, j]), op.A_I[1])] for i, j in sel])
            rhs = sympy.Matrix([sympy.Rational(int(Wr[i, j]), dK) for i, j in sel])
            try:
                sol, params = Mx.gauss_jordan_solve(rhs)
                al_nu, al_I = Fr(int(sol[0].p), int(sol[0].q)), Fr(int(sol[1].p), int(sol[1].q))
                # full verification:  Wr * dnu * dI == dK (al_nu GA dI + al_I GI dnu)
                dn, dI = op.A_nu[1], op.A_I[1]
                f1 = dn * dI * al_nu.denominator * al_I.denominator
                c1 = dK * int(al_nu.numerator * al_I.denominator) * dI; c2 = dK * int(al_I.numerator * al_nu.denominator) * dn
                assert (abs(f1) * float(np.abs(Wr).max()) < 2 ** 62) and (abs(c1) * float(np.abs(GA).max()) + abs(c2) * float(np.abs(GI).max()) < 2 ** 62)
                full = bool(np.array_equal(Wr * f1, c1 * GA + c2 * GI))
                print('  ray axis %d (side %s): wrong-symmetry part of G(C+C_K) = (al_nu/2) G A_nu + (al_I/2) G A_I with al_nu = %s, al_I = %s ; verified on all entries: %s'
                      % (r, 'S' if r == 3 else 'T', al_nu, al_I, full))
                if full: rec['shift'][r] = (al_nu, al_I)
            except Exception as e:
                print('  ray axis %d: NOT solvable (%s)' % (r, type(e).__name__))
            # symmetry of G A_nu, G B
            GB = imul(G, op.B[0])
            print('     G A_nu^T = %+d G A_nu,  G B^T = %+d G B' % (1 if np.array_equal(GA, GA.T) else -1 if np.array_equal(GA, -GA.T) else 0, 1 if np.array_equal(GB, GB.T) else -1 if np.array_equal(GB, -GB.T) else 0))
        for key, Mx in MT.items():
            GM = imul(G, Mx)
            ty = 'antisymmetric' if not (GM + GM.T).any() else ('symmetric' if not (GM - GM.T).any() else 'neither')
            rec['Msym'][key] = ty
            print('  G M_T, %s s=%+d eps_C=%+d: %s  (needed for a Hermitian-type pencil: %s)' % (key[0], key[1], key[2], ty, 'antisymmetric' if eps == 1 else 'symmetric'))
            del GM
        gc.collect()
        out['forms'].append(rec)
pickle.dump(out, open('forms.pkl', 'wb'))
print('time %.0f s' % (time.time() - t0))
