"""Part 2 (a),(b): symbol ranks of the gauge-perpendicular family, all blocks, mod two primes (labelled),
plus exact Bareiss ranks for headline members.  Output: out_run2a.txt"""
import sys, time, itertools, numpy as np
from fractions import Fraction
from sym import *
from cl import Cl
PS = pick_primes(); IS = [sqrt_m1(p) for p in PS]
out = open('out_run2a.txt', 'w')
def P(*a):
    s = ' '.join(str(x) for x in a); print(s); out.write(s + '\n'); out.flush()
P("primes (both = 1 mod 4, i -> sqrt(-1) mod p):", PS)

def res(z, k):  # gaussian rational (re, im) -> residue mod PS[k]
    re, im = z
    p = PS[k]
    f = lambda x: (Fraction(x).numerator * pow(Fraction(x).denominator, p - 2, p)) % p
    return (f(re) + IS[k] * f(im)) % p

def umember(al, be, ga, de):
    """u-type real member al*E3A + be*OmE3A + ga*E3C + de*OmE3C -> (cL,cR,cLp,cRp)"""
    return ((-al, ga), (-al, -ga), (-be, de), (-be, -de))

def rank_member(B, coef):
    tot = []
    for k in (0, 1):
        p = PS[k]
        M = np.zeros_like(B['L'])
        for name, z in zip(('L', 'R', 'Lp', 'Rp'), coef):
            if z == (0, 0) or name not in B: continue
            M = (M + (B[name] % p) * res(z, k)) % p
        tot.append(int(batch_rank_mod(M, p).sum()))
    return tot

def exact_total(B, coef):
    """exact rank (realified if complex) summed over blocks; coef integer gaussian"""
    cplx = any(z[1] != 0 for z in coef)
    nb = B['L'].shape[0]
    Re = np.zeros_like(B['L']); Im = np.zeros_like(B['L'])
    for name, z in zip(('L', 'R', 'Lp', 'Rp'), coef):
        if name not in B: continue
        Re += B[name] * int(z[0]); Im += B[name] * int(z[1])
    tot = 0; cache = {}
    for b in range(nb):
        if cplx:
            M = np.block([[Re[b], -Im[b]], [Im[b], Re[b]]])
        else:
            M = Re[b]
        key = M.tobytes()
        if key not in cache: cache[key] = exact_rank(M.tolist())
        tot += cache[key]
    return (tot // 2 if cplx else tot), len(cache)

def setup(q, p, omega):
    cl = Cl(q)
    m = build_LR(cl, p, omega=omega)
    comps = components(list(m.values()))
    B = {k: extract_blocks(v, comps) for k, v in m.items()}
    return cl, B, comps

n = 14
SIGS = {'(7,7)': [1] * 7 + [-1] * 7, '(8,6)': [1] * 8 + [-1] * 6}
def covs(q):
    e = lambda *ix: [1 if i in ix else 0 for i in range(n)]
    return {'positive-norm e0': e(0), 'negative-norm e13': e(13), 'null e0+e13': e(0, 13), 'positive 2e0+e13 (oblique)': [2] + [0] * 12 + [1]}

named = [
 ("E3A", umember(1, 0, 0, 0)), ("E3C", umember(0, 0, 1, 0)),
 ("mix E3A+E3C", umember(1, 0, 1, 0)), ("mix E3A+2E3C", umember(1, 0, 2, 0)), ("mix 2E3A+E3C", umember(2, 0, 1, 0)),
 ("mix E3A-E3C", umember(1, 0, -1, 0)), ("mix 3E3A+5E3C", umember(3, 0, 5, 0)), ("mix E3A+7E3C", umember(1, 0, 7, 0)),
 ("mix 100E3A+E3C", umember(100, 0, 1, 0)),
 ("L alone (not real on u; real on Cl)", ((1, 0), (0, 0), (0, 0), (0, 0))),
 ("Cl-real: {G,.}+2[G,.] (cL=3,cR=-1)", ((3, 0), (-1, 0), (0, 0), (0, 0))),
 ("Cl-real: 3{G,.}+[G,.] (cL=4,cR=2)", ((4, 0), (2, 0), (0, 0), (0, 0))),
 ("L+iR", ((1, 0), (0, 1), (0, 0), (0, 0))),
 ("OmE3A", umember(0, 1, 0, 0)), ("OmE3C", umember(0, 0, 0, 1)),
 ("(1-Om)E3A", umember(1, -1, 0, 0)), ("(1+Om)E3A", umember(1, 1, 0, 0)), ("(2+Om)E3A", umember(2, 1, 0, 0)),
 ("(1+3Om)E3A", umember(1, 3, 0, 0)), ("(1+Om)E3C", umember(0, 0, 1, 1)), ("(2-5Om)E3C", umember(0, 0, 2, -5)),
 ("E3A+OmE3C", umember(1, 0, 0, 1)), ("OmE3A+E3C", umember(0, 1, 1, 0)),
 ("E3A+OmE3A+E3C+OmE3C", umember(1, 1, 1, 1)), ("2E3A+OmE3A+E3C+2OmE3C  (ag=bd)", umember(2, 1, 1, 2)),
 ("2E3A+OmE3A+E3C-2OmE3C (ag=-bd)", umember(2, 1, 1, -2)),
 ("E3A+2OmE3A+3E3C+5OmE3C", umember(1, 2, 3, 5)), ("3E3A-OmE3A+2E3C+7OmE3C", umember(3, -1, 2, 7)),
 ("(1-Om)(E3A+2E3C)", umember(1, -1, 2, -2)), ("E3A + i-type: al=1,de=1", umember(1, 0, 0, 1)),
 ("al=1,be=0,ga=0,de=1 [c'=i c]", umember(1, 0, 0, 1)), ("al=1,de=-1", umember(1, 0, 0, -1)),
 ("al=1,be=2,ga=2,de=-1 [c'=-ic-type?]", umember(1, 2, 2, -1)),
]

def predict(coef, s):
    """lemma prediction: 'w=1' / 'chiral' / 'generic' using exact gaussian arithmetic. s = Omega^2."""
    cL, cR, cLp, cRp = [complex(*map(float, z)) for z in coef]
    rs = 1 if s == 1 else 1j
    chir = [cL - rs * cLp, cL + rs * cLp, cR - rs * cRp, cR + rs * cRp]
    nz = sum(1 for x in chir if abs(x) < 1e-12)
    if nz: return f"chiral-stratum({nz} of 4 chiral coefficients vanish)"
    num = cR * cR - s * cRp * cRp; den = cL * cL - s * cLp * cLp
    w = num / den
    return "w=1" if abs(w - 1) < 1e-12 else f"w={w:.4g}"

t0 = time.time()
for sname, q in SIGS.items():
    s = -1
    cltmp = Cl(q); s = int(cltmp.sign(cltmp.full, cltmp.full))
    P(f"\n===== signature {sname}; Omega^2 = {s}")
    for cname, p in covs(q).items():
        cl, B, comps = setup(q, p, True)
        shapes = {}
        for r, c in comps: shapes[(len(r), len(c))] = shapes.get((len(r), len(c)), 0) + 1
        nfull = n * cl.N
        P(f"\n--- covector {cname}: g(p,p) = {sum(q[i]*p[i]*p[i] for i in range(n))}; components (rows x cols : count) {shapes}; dim V = {nfull}, gauge = {cl.N}, elliptic-mod-gauge rank = {nfull - cl.N}")
        for name, coef in named:
            r = rank_member(B, coef)
            P(f"   {name:42s} rank mod p1, p2 = {r[0]:7d} {r[1]:7d}   kernel beyond gauge = {nfull - cl.N - r[0]:6d}   lemma class: {predict(coef, s)}   [{time.time()-t0:.0f}s]")
        if cname.startswith('positive-norm') or cname.startswith('null'):
            for name, coef in (named[0], named[1], named[3], named[15], named[17]):
                r, nu = exact_total(B, coef)
                P(f"   EXACT (Bareiss over Z, all blocks; {nu} distinct blocks) {name:20s} rank = {r}  kernel beyond gauge = {nfull - cl.N - r}   [{time.time()-t0:.0f}s]")
out.close()
