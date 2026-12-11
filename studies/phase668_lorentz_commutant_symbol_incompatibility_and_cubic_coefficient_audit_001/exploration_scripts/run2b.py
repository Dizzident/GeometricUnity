"""Part 2 continued: Euclidean signature, chiral strata (zero patterns), exact determinant polynomials of the pure
pencil L + zR (exact exceptional locus), 4-parameter grid, k/p split, covector-independent kernel."""
import sys, time, itertools, numpy as np, sympy, scipy.sparse as sp
from fractions import Fraction
from sym import *
from cl import Cl, popcount
PS = pick_primes(); IS = [sqrt_m1(p) for p in PS]
what = sys.argv[1]
out = open(f'out_run2b_{what}.txt', 'w')
def P(*a):
    s = ' '.join(str(x) for x in a); print(s, flush=True); out.write(s + '\n'); out.flush()
def res(z, k):
    re, im = z; p = PS[k]
    f = lambda x: (Fraction(x).numerator * pow(Fraction(x).denominator, p - 2, p)) % p
    return (f(re) + IS[k] * f(im)) % p
def umember(al, be, ga, de): return ((-al, ga), (-al, -ga), (-be, de), (-be, -de))
def rank_member(B, coef, primes=(0, 1)):
    tot = []
    for k in primes:
        p = PS[k]; M = np.zeros_like(B['L'])
        for name, z in zip(('L', 'R', 'Lp', 'Rp'), coef):
            if z == (0, 0) or name not in B: continue
            M = (M + (B[name] % p) * res(z, k)) % p
        tot.append(int(batch_rank_mod(M, p).sum()))
    return tot
def setup(q, p, omega):
    cl = Cl(q); m = build_LR(cl, p, omega=omega); comps = components(list(m.values()))
    return cl, {k: extract_blocks(v, comps) for k, v in m.items()}, comps
n = 14; e = lambda *ix: [1 if i in ix else 0 for i in range(n)]
t0 = time.time()
gm = lambda a, b: (Fraction(a), Fraction(b))
def cadd(x, y): return (x[0] + y[0], x[1] + y[1])
def cmulg(x, y): return (x[0] * y[0] - x[1] * y[1], x[0] * y[1] + x[1] * y[0])
def from_chiral(uL, vL, uR, vR, s):
    """(cL,cR,cLp,cRp) from chiral coefficients uL = cL - r cLp, vL = cL + r cLp, uR = cR - r cRp, vR = cR + r cRp, r = sqrt(s)"""
    half = gm(Fraction(1, 2), 0)
    rinv = gm(1, 0) if s == 1 else gm(0, -1)     # 1/r
    cL = cmulg(half, cadd(uL, vL)); cLp = cmulg(cmulg(half, rinv), cadd(vL, (-uL[0], -uL[1])))
    cR = cmulg(half, cadd(uR, vR)); cRp = cmulg(cmulg(half, rinv), cadd(vR, (-uR[0], -uR[1])))
    return (cL, cR, cLp, cRp)

if what == 'euclid':
    named = [("E3A", umember(1, 0, 0, 0)), ("E3C", umember(0, 0, 1, 0)), ("mix E3A+E3C", umember(1, 0, 1, 0)), ("mix E3A+2E3C", umember(1, 0, 2, 0)),
             ("mix 2E3A+E3C", umember(2, 0, 1, 0)), ("mix 3E3A-5E3C", umember(3, 0, -5, 0)), ("mix E3A+7E3C", umember(1, 0, 7, 0)), ("mix 100E3A+E3C", umember(100, 0, 1, 0)),
             ("L alone", ((1, 0), (0, 0), (0, 0), (0, 0))), ("3L-R", ((3, 0), (-1, 0), (0, 0), (0, 0))),
             ("OmE3A", umember(0, 1, 0, 0)), ("(1+Om)E3A", umember(1, 1, 0, 0)), ("(2+Om)E3A", umember(2, 1, 0, 0)), ("(1+3Om)E3A", umember(1, 3, 0, 0)), ("(2-5Om)E3C", umember(0, 0, 2, -5)),
             ("variational complex: c=1, c'=i  [c^2+c'^2=0]", ((1, 0), (1, 0), (0, 1), (0, 1))),
             ("variational complex: c=1+2i, c'=3-i", ((1, 2), (1, 2), (3, -1), (3, -1))),
             ("2E3A+OmE3A+E3C+2OmE3C", umember(2, 1, 1, 2)), ("2E3A+OmE3A+E3C-2OmE3C", umember(2, 1, 1, -2)), ("E3A+2OmE3A+3E3C+5OmE3C", umember(1, 2, 3, 5))]
    for sname, q in (('(14,0)', [1] * 14), ('(0,14)', [-1] * 14)):
        s = int(Cl(q).sign((1 << 14) - 1, (1 << 14) - 1))
        for cname, p in (('e0', e(0)), ('oblique 2e0+e1-3e5', [2, 1, 0, 0, 0, -3] + [0] * 8)):
            cl, B, comps = setup(q, p, True); nfull = n * cl.N
            P(f"\n--- signature {sname} (definite: every nonzero real covector is non-null), Omega^2 = {s}, covector {cname}; blocks {B['L'].shape}")
            for name, coef in named:
                r = rank_member(B, coef)
                w = None
                P(f"   {name:48s} rank mod p1,p2 = {r[0]:7d} {r[1]:7d}  kernel beyond gauge = {nfull - cl.N - r[0]:6d}  [{time.time()-t0:.0f}s]")

if what == 'patterns':
    for sname, q, covl in (('(7,7)', [1] * 7 + [-1] * 7, (('e0', e(0)), ('null e0+e13', e(0, 13)))), ('(8,6)', [1] * 8 + [-1] * 6, (('e0', e(0)), ('e13', e(13)), ('null e0+e13', e(0, 13)))), ('(14,0)', [1] * 14, (('e0', e(0)),))):
        s = int(Cl(q).sign((1 << 14) - 1, (1 << 14) - 1))
        for cname, p in covl:
            cl, B, comps = setup(q, p, True); nfull = n * cl.N
            P(f"\n--- signature {sname}, Omega^2 = {s}, covector {cname}: rank by zero-pattern of the chiral coefficients (uL,vL,uR,vR); two different generic fillings each")
            for pat in itertools.product((0, 1), repeat=4):
                if sum(pat) == 0: continue
                rr = []
                for fill in ((gm(2, 1), gm(3, -1), gm(1, 5), gm(-2, 3)), (gm(1, 0), gm(1, 2), gm(5, 1), gm(1, -7))):
                    ch = [f if b else gm(0, 0) for f, b in zip(fill, pat)]
                    coef = from_chiral(*ch, s)
                    rr.append(rank_member(B, coef, primes=(0,))[0])
                # with all four nonzero also the w = 1 member
                extra = ''
                if sum(pat) == 4:
                    coef = from_chiral(gm(2, 1), gm(3, -1), gm(3, -1), gm(2, 1), s)   # uR vR = uL vL -> w = 1
                    extra = f"; at w=1: {rank_member(B, coef, primes=(0,))[0]}"
                P(f"   pattern uL,vL,uR,vR nonzero = {pat}: rank mod p1 = {rr}  kernel beyond gauge = {nfull - cl.N - rr[0]}{extra}  [{time.time()-t0:.0f}s]")

def exact_det(M):
    A = [[int(x) for x in row] for row in M]; nn = len(A); prev = 1; sign = 1
    for c in range(nn):
        piv = None
        for r in range(c, nn):
            if A[r][c] != 0: piv = r; break
        if piv is None: return 0
        if piv != c: A[c], A[piv] = A[piv], A[c]; sign = -sign
        pr = A[c]; pv = pr[c]
        for r in range(c + 1, nn):
            row = A[r]; f = row[c]
            A[r] = [(pv * x - f * y) // prev for x, y in zip(row, pr)]
        prev = pv
    return sign * A[nn - 1][nn - 1]

if what == 'detpoly':
    z = sympy.Symbol('z')
    for sname, q, p in (('(7,7) e0', [1] * 7 + [-1] * 7, e(0)), ('(7,7) e13', [1] * 7 + [-1] * 7, e(13)), ('(8,6) e0', [1] * 8 + [-1] * 6, e(0)), ('(8,6) e13', [1] * 8 + [-1] * 6, e(13)), ('(14,0) e0', [1] * 14, e(0))):
        cl, B, comps = setup(q, p, False)
        nb, R, C = B['L'].shape; assert R == C
        cache = {}; polys = {}
        pts = list(range(-R // 2, -R // 2 + R + 1))
        for b in range(nb):
            key = B['L'][b].tobytes() + B['R'][b].tobytes()
            if key not in cache:
                cache[key] = tuple(exact_det((B['L'][b] + zz * B['R'][b]).tolist()) for zz in pts)
            polys[cache[key]] = polys.get(cache[key], 0) + 1
        P(f"\n--- {sname}: {nb} blocks of size {R}; {len(cache)} distinct (L,R) block pairs; {len(polys)} distinct determinant polynomials det(L_b + z R_b)  [{time.time()-t0:.0f}s]")
        facs = {}
        for vals, cnt in polys.items():
            pol = sympy.factor(sympy.interpolate(list(zip(pts, vals)), z))
            facs[pol] = facs.get(pol, 0) + cnt
        allfactors = set()
        for pol, cnt in sorted(facs.items(), key=lambda kv: -kv[1]):
            P(f"   {cnt:6d} blocks: det = {pol}")
            for f, mlt in sympy.factor_list(pol)[1]: allfactors.add(f)
        P(f"   irreducible factors occurring: {allfactors}")
        P(f"   => the pencil cL*L + cR*R (z = cR/cL) has full rank {nb*R} = dim - gauge  iff no factor vanishes; exceptional z = roots of these factors (plus z = infinity checked separately: R alone)")
        r = rank_member(B, ((0, 0), (1, 0), (0, 0), (0, 0)))
        P(f"   R alone (z = infinity): rank mod p1,p2 = {r};   L alone (z=0): {rank_member(B, ((1,0),(0,0),(0,0),(0,0)))}")

if what == 'grid':
    q = [1] * 7 + [-1] * 7
    for cname, p, vals in (('e0', e(0), (-1, 0, 1, 2)), ('null e0+e13', e(0, 13), (0, 1, 2))):
        cl, B, comps = setup(q, p, True); nfull = n * cl.N
        table = {}; bad = 0; cnt = 0
        for al, be, ga, de in itertools.product(vals, repeat=4):
            if (al, be, ga, de) == (0, 0, 0, 0): continue
            v = (al, be, ga, de)
            first = next(x for x in v if x != 0)
            if first < 0: continue
            r = rank_member(B, umember(*v))
            c = complex(-al, ga); cp = complex(-be, de)
            u = c - cp; vv = c + cp
            if abs(u) < 1e-12 or abs(vv) < 1e-12: cls = 'chiral (c = +-c\')'
            elif al * ga == be * de: cls = 'al*ga = be*de (w=1)'
            else: cls = 'al*ga != be*de'
            table.setdefault(cls, {}); table[cls][tuple(r)] = table[cls].get(tuple(r), 0) + 1; cnt += 1
        P(f"\n--- (7,7), covector {cname}: grid (al,be,ga,de) in {vals}^4 up to overall sign, {cnt} members; al*E3A + be*OmE3A + ga*E3C + de*OmE3C")
        for cls, d in table.items():
            for r, c_ in d.items():
                P(f"   class [{cls}]: {c_} members with rank (mod p1, mod p2) = {r}, kernel beyond gauge = {nfull - cl.N - r[0]}")
        P(f"   [{time.time()-t0:.0f}s]")

if what == 'kp':
    for sname, q in (('(7,7)', [1] * 7 + [-1] * 7), ('(8,6)', [1] * 8 + [-1] * 6)):
        cl = Cl(q); N = cl.N; J = np.arange(N); dg = popcount(J) % 4
        isk = np.tile((dg == 1) | (dg == 2), n)
        for cname, p in (('e0', e(0)), ('e13', e(13)), ('null', e(0, 13))):
            m = build_LR(cl, p, omega=True)
            for nm, mat in (('E3A = -(L+R)', m['L'] + m['R']), ('(2+Om)E3A', 2 * (m['L'] + m['R']) + m['Lp'] + m['Rp'])):
                # does it preserve k and p classes?
                coo = mat.tocoo(); nz = coo.data != 0
                cross = int((isk[coo.row[nz]] != isk[coo.col[nz]]).sum())
                comps = components([mat]); Bm = extract_blocks(mat, comps)
                rk = batch_rank_mod(Bm, PS[0]); rk2 = batch_rank_mod(Bm, PS[1])
                ck = np.array([isk[c[0]] for r, c in comps]); assert all(isk[c].all() or (~isk[c]).all() for r, c in comps)
                ex_k = ex_p = 0; cache = {}
                for b in range(len(comps)):
                    key = Bm[b].tobytes()
                    if key not in cache: cache[key] = exact_rank(Bm[b].tolist())
                    if ck[b]: ex_k += cache[key]
                    else: ex_p += cache[key]
                dk = int(isk.sum()); dp = n * N - dk
                P(f"{sname} {cname} {nm}: entries mixing k and p classes: {cross}; rank on R^14(x)k: exact {ex_k} (mod p: {rk[ck].sum()},{rk2[ck].sum()}) of {dk} (gauge {dk//n}, kernel beyond gauge {dk - dk//n - ex_k}); on R^14(x)p: exact {ex_p} of {dp} (gauge {dp//n}, kernel beyond gauge {dp - dp//n - ex_p})  [{time.time()-t0:.0f}s]")
            mat = m['L'] - m['R']; coo = mat.tocoo(); nz = coo.data != 0
            P(f"{sname} {cname} E3C-type (L-R): entries preserving the class: {int((isk[coo.row[nz]] == isk[coo.col[nz]]).sum())} of {int(nz.sum())} (so it maps k -> p and p -> k)")

if what == 'common':
    for sname, q in (('(7,7)', [1] * 7 + [-1] * 7), ('(8,6)', [1] * 8 + [-1] * 6), ('(14,0)', [1] * 14)):
        cl = Cl(q); N = cl.N
        for nm, cf in (('E3A (L+R)', (1, 1)), ('E3C (L-R)', (1, -1)), ('L+2R', (1, 2)), ('L alone', (1, 0))):
            Nm = None
            for a in range(n):
                m = build_LR(cl, e(a), omega=False)
                S = cf[0] * m['L'] + cf[1] * m['R']
                Nm = S.T @ S if Nm is None else Nm + S.T @ S
            comps = components([Nm]); Bm = extract_blocks(Nm.tocsr(), comps)
            cache = {}; tot = 0; dim = 0
            for b in range(len(comps)):
                key = Bm[b].tobytes()
                if key not in cache: cache[key] = exact_rank(Bm[b].tolist())
                tot += cache[key]; dim += len(comps[b][1])
            zero_cols = n * N - dim
            P(f"{sname} {nm}: covector-independent kernel (common kernel of sigma(e_a), a = 0..13; exact) = {n*N - tot}  (blocks {Bm.shape}, isolated zero columns {zero_cols})  [{time.time()-t0:.0f}s]")
out.close()
