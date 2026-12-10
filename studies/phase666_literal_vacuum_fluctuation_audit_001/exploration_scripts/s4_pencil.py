#!/usr/bin/env python3
"""x667 S4 step 3: EXACT mode problem of the sector homogeneous under the unimodular affine group, at the Einstein point (L=1):
     t = f(tau) * (Aff(4)-invariant tensor),  f = exp(s tau),  e_I'(tau) = 1,  box f = (s^2 + alpha s) f / g_I',  alpha = -5, g_I' = 5.
     exact pencil   s~ B_A + B_Cs + x0 B_M ,   s~ = s + alpha/2 ,   B_M = Hess1 - c (I) or N1 - c (II),  c = 312 -/+ 15/(2 rho), rho = x0^2
     frozen pencil  s  B_A        + x0 B_M     (curvature term dropped)
Both are even in their variable; Q(z) := det as a polynomial in z = s~^2 (exact) or z = s^2 (frozen), computed by exact
evaluation + interpolation over Q.  Dictionary:  frozen shell u = rho f_i(c)  <->  z = -g_I' u.
   exact:  eigenvalue of -box on the profile:  u_box = -(z - alpha^2/4)/g_I' = -z/5 + 5/4   (units 1/L).
   z < 0: oscillatory profile (normalisable in the delta sense); z > 0: real exponents; z complex: growing oscillation.
usage: s4_pencil.py eps theory"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, sympy as sy
t0 = time.time()
eps = int(sys.argv[1]) if len(sys.argv) > 1 else 1
theory = sys.argv[2] if len(sys.argv) > 2 else 'I'
rhos = [Fr(x) for x in (sys.argv[3].split(',') if len(sys.argv) > 3 else ['1/100', '1/4', '1', '4', '25', '400'])]
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
d = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x667/s4_ops_eps%d.pkl' % eps, 'rb'))
Gi, BN, BNp, BA, BCs, alpha, gI, deg, cls = d['Gi'], d['BN'], d['BNp'], d['BA'], d['BCs'], d['alpha'], d['gI'], d['deg'], d['cls']
n = len(deg)
P('=== x667 S4 exact homogeneous pencil; eps=%+d theory %s; dim V^{so(1,3)} = %d; alpha = %s, g_I\' = %s' % (eps, theory, n, alpha, gI))
BH = (2 * BN + BNp) * Fr(1, 3) if theory == 'I' else BN * Fr(1)
kp = np.array([0 if dd % 4 in (1, 2) else 1 for dd in deg]); par = deg % 2
lab = [(int(cls[i]), int(kp[i])) for i in range(n)]
# block diagonality
okb = True
for M in (Gi, BH, BA, BCs):
    for i in range(n):
        for j in range(n):
            if M[i, j] != 0 and lab[i] != lab[j]: okb = False
P('all forms block diagonal w.r.t. (PT class, k/p part):', okb)
okp = all((Gi[i, j] == 0 and BH[i, j] == 0) for i in range(n) for j in range(n) if par[i] != par[j]) and all((BA[i, j] == 0 and BCs[i, j] == 0) for i in range(n) for j in range(n) if par[i] == par[j])
P('G, M preserve Clifford parity; A, C_s flip it:', okp)
blocks = {}
for i in range(n): blocks.setdefault(lab[i], []).append(i)
P('blocks (class, k=0/p=1): sizes (even, odd):', {k: (sum(1 for i in v if par[i] == 0), sum(1 for i in v if par[i] == 1)) for k, v in sorted(blocks.items())})

def det_frac(M):
    nn = len(M); D = Fr(1); A = []
    for row in M:
        l = 1
        for x in row: l = l * x.denominator // math.gcd(l, x.denominator)
        A.append([int(x * l) for x in row]); D *= l
    sign = 1; prev = 1
    for k in range(nn - 1):
        if A[k][k] == 0:
            sw = next((i for i in range(k + 1, nn) if A[i][k] != 0), None)
            if sw is None: return Fr(0)
            A[k], A[sw] = A[sw], A[k]; sign = -sign
        pk = A[k][k]; Ak = A[k]
        for i in range(k + 1, nn):
            Ai = A[i]; aik = Ai[k]
            if aik == 0:
                for j in range(k + 1, nn): Ai[j] = (Ai[j] * pk) // prev
            else:
                for j in range(k + 1, nn): Ai[j] = (Ai[j] * pk - aik * Ak[j]) // prev
            Ai[k] = 0
        prev = pk
    return Fr(sign * A[nn - 1][nn - 1]) / D

def newton_interp(xs, ys):
    """exact polynomial through (xs, ys); returns coefficient list (lowest first)"""
    m = len(xs); c = list(ys)
    for j in range(1, m):
        for i in range(m - 1, j - 1, -1):
            c[i] = (c[i] - c[i - 1]) / (xs[i] - xs[i - j])
    poly = [Fr(0)]
    for i in range(m - 1, -1, -1):
        # poly = poly * (x - xs[i]) + c[i]
        new = [Fr(0)] * (len(poly) + 1)
        for k_, v in enumerate(poly):
            new[k_ + 1] += v; new[k_] -= v * xs[i]
        new[0] += c[i]; poly = new
    while len(poly) > 1 and poly[-1] == 0: poly.pop()
    return poly

zs = sy.Symbol('z')
def charpoly(idx, rho, cval, exact):
    E = [i for i in idx if par[i] == 0]; O = [i for i in idx if par[i] == 1]
    order = E + O; ne = len(E); nn = len(order)
    Mee = [[BH[i, j] - cval * Gi[i, j] for j in E] for i in E]
    Moo = [[rho * (BH[i, j] - cval * Gi[i, j]) for j in O] for i in O]
    dmax = min(ne, nn - ne) + 2
    xs = []; ys = []
    for sv in range(0, dmax + 1):
        M = [[Fr(0)] * nn for _ in range(nn)]
        for a in range(ne):
            for b in range(ne): M[a][b] = Fr(Mee[a][b])
        for a in range(nn - ne):
            for b in range(nn - ne): M[ne + a][ne + b] = Fr(Moo[a][b])
        for a, i in enumerate(E):
            for b, j in enumerate(O):
                v = sv * BA[i, j] + (BCs[i, j] if exact else 0)
                w = sv * BA[j, i] + (BCs[j, i] if exact else 0)
                M[a][ne + b] = Fr(v); M[ne + b][a] = Fr(w)
        xs.append(Fr(sv * sv)); ys.append(det_frac(M))
    co = newton_interp(xs, ys)
    return sy.Poly(sum(sy.Rational(c_.numerator, c_.denominator) * zs ** k_ for k_, c_ in enumerate(co)), zs), (ne, nn - ne)

def root_report(Q, name):
    if Q.is_zero: return dict(zero=True)
    dz = Q.degree()
    fl = sy.factor_list(Q.as_expr(), zs)
    info = dict(deg=dz, neg=0, pos=0, zero=0, cplx=0, roots=[], maxmult=1)
    for fac, mult in fl[1]:
        pf = sy.Poly(fac, zs)
        if mult > info['maxmult']: info['maxmult'] = mult
        nneg = pf.count_roots(-sy.oo, 0) - (1 if pf.eval(0) == 0 else 0); z0 = 1 if pf.eval(0) == 0 else 0
        npos = pf.count_roots(0, sy.oo) - z0
        info['neg'] += mult * nneg; info['pos'] += mult * npos; info['zero'] += mult * z0; info['cplx'] += mult * (pf.degree() - nneg - npos - z0)
        if pf.degree() == 1:
            r = -pf.all_coeffs()[1] / pf.all_coeffs()[0]; info['roots'].append((complex(float(r)), mult, str(r)))
        else:
            rr = pf.real_roots(multiple=False)
            for r_ in rr:
                r0 = r_[0] if isinstance(r_, tuple) else r_
                info['roots'].append((complex(float(sy.N(r0, 25))), mult, None))
            ncx = pf.degree() - len(rr)
            if ncx > 0:
                try:
                    import mpmath
                    mpmath.mp.dps = 60
                    allr = mpmath.polyroots([mpmath.mpf(int(c_.p)) / mpmath.mpf(int(c_.q)) for c_ in pf.all_coeffs()], maxsteps=4000, extraprec=2000)
                    for r in allr:
                        if abs(r.imag) > mpmath.mpf(10) ** (-30) * (1 + abs(r.real)): info['roots'].append((complex(r), mult, None))
                except Exception as ex:
                    info['roots'].append((complex(float('nan'), float('nan')), mult * ncx, None))
    return info

# frozen shell functions (theory I/II, this eps) from s3b output, for the dictionary
import re
txt = open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s3b_eps%d.txt' % eps).read().split('THEORY II')[0 if theory == 'I' else 1]
tab = txt.split('SHELL TABLE')[1].split('ALGEBRAIC DIRECTIONS')[0].strip().split('\n')[2:]
cs = sy.Symbol('c'); shells = []
for line in tab:
    parts = [x.strip() for x in line.split('|')]
    if len(parts) >= 4: shells.append((parts[0], parts[1], int(parts[2]), sy.sympify(parts[3])))

for rho in rhos:
    cval = Fr(312) - eps * Fr(15, 2) / rho
    P(''); P('#' * 110)
    P('rho = L x0^2 = %s   (x0 = sqrt(rho));  c = %s' % (rho, cval))
    crat = sy.Rational(cval.numerator, cval.denominator)
    fro_pred = {}
    for (nm, sub, mult, f) in shells:
        v = f.subs(cs, crat)
        if v.is_finite: fro_pred.setdefault(sy.nsimplify(-gI * sy.Rational(rho.numerator, rho.denominator) * v), []).append(nm.split(' [')[0])
    tot = dict(fr=[0, 0, 0, 0], ex=[0, 0, 0, 0]); degs = [0, 0]
    for key in sorted(blocks):
        idx = blocks[key]
        Qf, sz = charpoly(idx, rho, cval, False); Qe, _ = charpoly(idx, rho, cval, True)
        inf_f = root_report(Qf, 'frozen'); inf_e = root_report(Qe, 'exact')
        P('--- block (PT class %d, %s part): size even %d / odd %d' % (key[0], 'k' if key[1] == 0 else 'p', sz[0], sz[1]))
        if inf_f.get('zero') is True or inf_e.get('zero') is True:
            P('    SINGULAR PENCIL: frozen det == 0: %s ; exact det == 0: %s' % (Qf.is_zero, Qe.is_zero)); continue
        # frozen: every root should be a predicted shell
        unmatched = 0; listing = []
        for (r, mult, exact_str) in sorted(inf_f['roots'], key=lambda t: t[0].real):
            if exact_str is None: unmatched += mult; listing.append('%.6g%+.3gj x%d (?)' % (r.real, r.imag, mult)); continue
            rv = sy.nsimplify(exact_str)
            nm = fro_pred.get(rv)
            if nm is None: unmatched += mult
            listing.append('z=%s (u/rho=%.6g) x%d [%s]' % (exact_str, float(-rv / gI / sy.Rational(rho.numerator, rho.denominator)), mult, ','.join(nm) if nm else 'UNMATCHED'))
        P('    FROZEN: deg_z %d ; roots z<0: %d, z>0: %d, z=0: %d, complex: %d ; all roots are S3 shells: %s' % (inf_f['deg'], inf_f['neg'], inf_f['pos'], inf_f['zero'], inf_f['cplx'], unmatched == 0))
        for l_ in listing: P('        ' + l_)
        P('    EXACT : deg_z %d ; roots z~<0 (oscillatory): %d, z~>0 (real exponents): %d, z~=0: %d, complex: %d ; max multiplicity of an irreducible factor: %d' %
          (inf_e['deg'], inf_e['neg'], inf_e['pos'], inf_e['zero'], inf_e['cplx'], inf_e['maxmult']))
        for (r, mult, exact_str) in sorted(inf_e['roots'], key=lambda t: (t[0].real, t[0].imag)):
            ub = -(r - float(alpha) ** 2 / 4) / gI
            P('        z~ = %s x%d   -> u_box = %.6g%s   (u_box/rho = %.6g)' % (exact_str if exact_str else ('%.10g%+.6gj' % (r.real, r.imag) if abs(r.imag) > 1e-12 else '%.12g' % r.real), mult,
              ub.real, ('%+.4gj' % ub.imag) if abs(ub.imag) > 1e-12 else '', (ub / float(rho)).real))
        for k_, v in (('fr', inf_f), ('ex', inf_e)):
            tot[k_][0] += v['neg']; tot[k_][1] += v['pos']; tot[k_][2] += v['zero']; tot[k_][3] += v['cplx']
        degs[0] += inf_f['deg']; degs[1] += inf_e['deg']
    P('TOTAL rho=%s: frozen deg %d (z<0 %d, z>0 %d, z=0 %d, complex %d) ; exact deg %d (z~<0 %d, z~>0 %d, z~=0 %d, complex %d)' % ((rho, degs[0]) + tuple(tot['fr']) + (degs[1],) + tuple(tot['ex'])))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s4_pencil_eps%d_%s.txt' % (eps, theory), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
