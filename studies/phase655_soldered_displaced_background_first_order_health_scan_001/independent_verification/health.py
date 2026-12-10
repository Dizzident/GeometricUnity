"""Own health analysis of the 74-dim pencil along xi(u) = ((u+1)/2,0,0,(u-1)/2), xi^2 = u."""
import numpy as np, math
from fractions import Fraction as Fr
import sympy
from sympy import Poly, Symbol, QQ, ZZ
from sympy.polys.matrices import DomainMatrix
from model import *
import la

U = Symbol('u')
KEEP = [i for i in range(74) if i < 64 or HIDX[i - 64][0] != 0]   # delete h_00,h_01,h_02,h_03 -> spurious factor (u+1)^8

def int_det(M):
    M = np.asarray(M, dtype=object)
    den = 1
    rows = []
    tot = Fr(1)
    for r in M.tolist():
        d = 1
        for x in r: d = d * x.denominator // math.gcd(d, x.denominator)
        rows.append([ZZ(int(x * d)) for x in r]); tot *= d
    dd = DomainMatrix(rows, M.shape, ZZ).det()
    return Fr(int(dd)) / tot

def interp(points, vals):
    return Poly(sympy.interpolate(list(zip([sympy.Rational(p.numerator, p.denominator) for p in points], [sympy.Rational(v.numerator, v.denominator) for v in vals])), U), U, domain=QQ)

def poly_from_det(fun, degbound):
    pts = [Fr(k) for k in range(-(degbound // 2) - 1, degbound - degbound // 2 + 2) if k != -1]
    pts = pts[:degbound + 1] if len(pts) >= degbound + 1 else pts
    vals = [int_det(fun(p)) for p in pts]
    # Newton interpolation, exact
    n = len(pts); coef = list(vals)
    for j in range(1, n):
        for i in range(n - 1, j - 1, -1):
            coef[i] = (coef[i] - coef[i - 1]) / (pts[i] - pts[i - j])
    p = Poly(0, U, domain=QQ)
    for i in range(n - 1, -1, -1):
        p = p * Poly(U - sympy.Rational(pts[i].numerator, pts[i].denominator), U, domain=QQ) + Poly(sympy.Rational(coef[i].numerator, coef[i].denominator), U, domain=QQ)
    return p

def shell_local(Pfun, u0, generic=4):
    """kernel, residue inertia on kernel, number of Jordan chains (length>=2) at u0"""
    u0 = Fr(u0)
    P0 = Pfun(u0)
    # derivative: pencil is quadratic in u: P'(u0) = (P(u0+1) - P(u0-1))/2
    P1 = (Pfun(u0 + 1) - Pfun(u0 - 1)) / 2
    Nk = la.nullspace(P0)
    Rm = Nk @ P1 @ Nk.T
    ine = la.inertia(Rm)
    return dict(u=u0, kernel=len(Nk), residue=ine, chains=ine[2] - generic, N=Nk)

def analyze(Pfun, n=74, generic_expected=4, keep=KEEP, degbound=78, spurious=8, label='', verbose=True, tonly=False):
    out = {}
    gen_rank = la.rank(Pfun(Fr(7, 3)))
    out['offshell_kernel'] = n - gen_rank
    if tonly:
        f = lambda u: Pfun(u)
    else:
        f = lambda u: Pfun(u)[np.ix_(keep, keep)]
    p = poly_from_det(f, degbound)
    if not tonly and p.is_zero:
        out['charpoly'] = 'ZERO (kernel > deleted set)'; return out
    if not tonly:
        sp = Poly((U + 1) ** spurious, U, domain=QQ)
        q, r = sympy.div(p, sp, domain=QQ)
        assert r.is_zero, 'spurious factor not present'
        p = q
    out['degree'] = p.degree()
    fl = sympy.factor_list(p.as_expr(), U)
    out['factors'] = [(str(f_), m_) for f_, m_ in fl[1]]
    shells = []
    nonreal = 0
    for f_, m_ in fl[1]:
        pf = Poly(f_, U, domain=QQ)
        nreal = pf.count_roots()
        nonreal += (pf.degree() - nreal) * m_
        if pf.degree() == 1:
            r0 = -pf.all_coeffs()[1] / pf.all_coeffs()[0]
            shells.append((Fr(int(r0.p), int(r0.q)), m_, True))
        else:
            for iv in pf.intervals():
                (lo, hi), _ = iv
                shells.append(((Fr(int(lo.p), int(lo.q)) + Fr(int(hi.p), int(hi.q))) / 2, m_, False))
    out['nonreal_roots'] = nonreal
    shells.sort(key=lambda s: s[0])
    res = []
    for (u0, m_, rat) in shells:
        d = dict(u=str(u0) if rat else '~%.6g' % float(u0), mult=m_, rational=rat)
        if rat and not tonly:
            L = shell_local(Pfun, u0, out['offshell_kernel'])
            d.update(kernel=L['kernel'] - out['offshell_kernel'], residue=L['residue'][:2], chains=L['chains'])
        elif rat and tonly:
            L = shell_local(Pfun, u0, 0)
            d.update(kernel=L['kernel'], residue=L['residue'][:2], chains=L['chains'])
        res.append(d)
    out['shells'] = res
    # inertia jumps for irrational shells
    if any(not s[2] for s in shells):
        reals = sorted(set(float(s[0]) for s in shells))
        # sample points: rational midpoints (approximate) between consecutive distinct real roots
        allr = []
        for f_, m_ in fl[1]:
            pf = Poly(f_, U, domain=QQ)
            for (lo, hi), _ in pf.intervals(eps=sympy.Rational(1, 10 ** 6)):
                allr.append((Fr(int(lo.p), int(lo.q)), Fr(int(hi.p), int(hi.q)), m_))
        allr.sort()
        pts = [allr[0][0] - 1] + [(allr[i][1] + allr[i + 1][0]) / 2 for i in range(len(allr) - 1)] + [allr[-1][1] + 1]
        ins = [la.inertia(Pfun(pt)) for pt in pts]
        jumps = []
        for i, (lo, hi, m_) in enumerate(allr):
            dp = ins[i + 1][0] - ins[i][0]
            jumps.append(('%.6g' % float((lo + hi) / 2), m_, dp))
        out['inertia_jumps(u,mult,delta_p)'] = jumps
    return out

def verdict(out):
    bad = []
    if out['offshell_kernel'] != 4: bad.append(f"offshell kernel {out['offshell_kernel']}")
    if out.get('nonreal_roots', 0): bad.append(f"{out['nonreal_roots']} non-real roots")
    signs = set()
    for s in out.get('shells', []):
        uval = float(s['u'].replace('~', '')) if isinstance(s['u'], str) and '/' not in s['u'] else float(Fr(s['u']))
        if uval < 0: bad.append(f"spacelike shell {s['u']}")
        if 'residue' in s:
            if s['chains'] > 0: bad.append(f"Jordan chains at {s['u']} ({s['chains']})")
            if s['residue'][0]: signs.add(+1)
            if s['residue'][1]: signs.add(-1)
    for (u, m_, dp) in out.get('inertia_jumps(u,mult,delta_p)', []):
        if abs(dp) != m_: bad.append(f"shell {u}: |delta p|={abs(dp)} < mult {m_} (mixed sign or chain)")
        elif dp > 0: signs.add(+1)
        else: signs.add(-1)
    if len(signs) > 1: bad.append('residues of both signs')
    return bad
