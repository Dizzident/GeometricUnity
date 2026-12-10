#!/usr/bin/env python3
"""x667 S3 part B: complete shell table of the frozen pencil (theories I and II), sign charts in c, residue inertias,
Jordan structure, special couplings.  Units: n_E = x0 = 1 (p in units of x0).  u = g(p,p)/x0^2.
   eps = +1 (L>0):  c = 312 - 15/(2 rho) < 312,  shells u = f(c)
   eps = -1 (L>0):  c = 312 + 15/(2 rho) > 312,  shells u = -f(c)       (verified by the literal eps=-1 run of s3a)
usage: s3b.py   (uses signature (8,6), eps=+1 reduced matrices recomputed here)"""
import sys, time, math, itertools
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp, sympy as sy
import cl, blocks, types13
from cl import NAX, NM, DIM, POP
t0 = time.time()
sig = cl.sig86(); eps = int(sys.argv[1]) if len(sys.argv) > 1 else 1
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x667 S3b  signature (8,6), eps=%+d (literal formulas); closed forms in c; physical range: %s' % (eps, 'c < 312' if eps == 1 else 'c > 312'))
C = cl.Cl(sig, eps); Ginv = C.ginv_diag()
N1 = (Ginv @ C.N_tilde()).tocsr(); N1p = (Ginv @ C.Np_tilde()).tocsr()
Gform = {f: C.G_up(f).astype(np.int64) for f in ('u', 'gl')}
cs, us = sy.symbols('c u')
def tosym(X): return sy.Matrix([[sy.Rational(x.numerator, x.denominator) for x in r] for r in X])
def dimH13(k): return 13 * math.comb(13, k) - math.comb(13, k + 1) - math.comb(13, k - 1)
kclass = lambda d: 'k' if d % 4 in (1, 2) else 'p'
data = {}
for c_ax in (sig.index(1), sig.index(-1)):
    sc = sig[c_ax]
    S = (Ginv @ C.S_tilde(c_ax)).tocsr()
    groups = blocks.groups_for_axes([c_ax])
    AS, idx = blocks.block_array(S, groups); AN, _ = blocks.block_array(N1, groups); ANp, _ = blocks.block_array(N1p, groups)
    types = {}
    for gi, (K0, classes) in enumerate(groups): types.setdefault(blocks.type_of(K0, sig, [c_ax]), []).append(gi)
    form = {}; hook = {}
    # weight-sign counts: for each m: number of blocks with Gred = +ref / -ref ; for hooks: inertia of G on the p-free copy
    for ty, gl_ in sorted(types.items()):
        gi = gl_[0]; K0 = groups[gi][0]; m = bin(K0).count('1'); idxrow = idx[gi]; nb = len(gl_)
        fv = types13.form_vectors(C, K0, c_ax)
        Vm = [types13.to_local(v, idxrow) for (_, _, v) in fv]; labs = [(lab, d) for (lab, d, _) in fv]
        gred = {}
        for f in Gform:
            Gb = Gform[f][idxrow]
            gred[f] = [[sum(Vm[i][t] * int(Gb[t]) * Vm[j][t] for t in range(len(idxrow))) for j in range(len(Vm))] for i in range(len(Vm))]
        if m not in form:
            form[m] = dict(labs=labs, XS=blocks.restrict(AS[gi].tolist(), Vm), XN=blocks.restrict(AN[gi].tolist(), Vm), XNp=blocks.restrict(ANp[gi].tolist(), Vm),
                           gref={f: gred[f] for f in Gform}, cnt={f: [0, 0] for f in Gform})
        for f in Gform:
            if gred[f] == form[m]['gref'][f]: form[m]['cnt'][f][0] += nb
            elif gred[f] == [[-x for x in r] for r in form[m]['gref'][f]]: form[m]['cnt'][f][1] += nb
            else: raise SystemExit('Gred mismatch')
        # hooks: p-free copies. B1-type hook H_{m+1}(W): coordinates (j,K+j), j not in K+c ; B2-type hook H_{m-1}(W): (j,K-j), j in K
        fvd = {lab: v for lab, d, v in fv}
        for (k, coords, vname) in ((m + 1, [j * NM + (K0 | (1 << j)) for j in range(NAX) if j != c_ax and not (K0 >> j) & 1], 'w'),
                                   (m - 1, [j * NM + (K0 ^ (1 << j)) for j in range(NAX) if (K0 >> j) & 1], 'c')):
            if len(coords) < 2: continue
            for f in Gform:
                Gf = Gform[f]
                npos = sum(1 for i in coords if Gf[i] > 0); nneg = len(coords) - npos
                nv = sum(int(Gf[i]) * fvd[vname][i] ** 2 for i in coords)
                assert nv != 0
                if nv > 0: npos -= 1
                else: nneg -= 1
                h = hook.setdefault(k, dict(inert={ff: [0, 0] for ff in Gform}))
                h['inert'][f][0] += npos * nb; h['inert'][f][1] += nneg * nb
        for (k, h_, hp_) in types13.hook_pairs(C, K0, c_ax, Gform['u']):
            Vh = [types13.to_local(h_, idxrow), types13.to_local(hp_, idxrow)]
            if 'XS' not in hook[k]:
                hook[k]['XS'] = blocks.restrict(AS[gi].tolist(), Vh); hook[k]['XN'] = blocks.restrict(AN[gi].tolist(), Vh); hook[k]['XNp'] = blocks.restrict(ANp[gi].tolist(), Vh)
                Gb = Gform['u'][idxrow]
                hook[k]['gref'] = [[sum(Vh[i][t] * int(Gb[t]) * Vh[j][t] for t in range(len(idxrow))) for j in range(2)] for i in range(2)]
    data[c_ax] = (form, hook)
    P('axis %d (g=%+d): reduced data built (%.1fs)' % (c_ax, sc, time.time() - t0))
    for k in sorted(hook):
        assert hook[k]['inert']['u'][0] + hook[k]['inert']['u'][1] == dimH13(k), (k, hook[k]['inert'], dimH13(k))
cpos, cneg = sig.index(1), sig.index(-1)

def build(theory):
    """returns list of shells: dict(sector, sub, mult, f (sympy rational function of c), A, B, size) and list of algebraic eigen-directions"""
    shells = []; algebraic = []; checks = []
    form, hook = data[cpos]; form2, hook2 = data[cneg]
    for k in sorted(hook):
        XN, XNp, XS = tosym(hook[k]['XN']), tosym(hook[k]['XNp']), tosym(hook[k]['XS'])
        Mh = (2 * XN + XNp) / 3 if theory == 'I' else XN
        assert Mh[0, 1] == 0 and Mh[1, 0] == 0
        mu1, mu2 = Mh[0, 0], Mh[1, 1]
        par = [k % 2, (k + 1) % 2]
        St = sy.Matrix(2, 2, lambda r, cc: (-XS[r, cc] if (par[r] == 0 and par[cc] == 1) else XS[r, cc]))
        s_ = sy.Symbol('s')
        pd = sy.Poly(sy.expand((Mh - cs * sy.eye(2) + s_ * St).det()), s_)
        A = pd.coeff_monomial(1); B = pd.coeff_monomial(s_ ** 2)
        if B != 0:
            f = sy.factor(-A / B)
            shells.append(dict(sector='hook H_%d(W) [deg %d,%d]' % (k, k, k + 1), kind='hook', k=k, sub=kclass(k), mult=dimH13(k), f=f, mus=(mu1, mu2), Ms=Mh, Ss=St, par=par))
        else:
            algebraic.append(dict(sector='hook H_%d(W) [deg %d]' % (k, k), mu=mu1, mult=dimH13(k), sub=kclass(k)))
            algebraic.append(dict(sector='hook H_%d(W) x G_p [deg %d]' % (k, k + 1), mu=mu2, mult=dimH13(k), sub=kclass(k + 1)))
    for m in sorted(form):
        F = form[m]; labs = F['labs']; XS, XN, XNp = tosym(F['XS']), tosym(F['XN']), tosym(F['XNp'])
        Mf = (2 * XN + XNp) / 3 if theory == 'I' else XN
        n = len(labs); par = [d % 2 for (_, d) in labs]; cls = [kclass(d) for (_, d) in labs]
        St = sy.Matrix(n, n, lambda r, cc: (-XS[r, cc] if (par[r] == 0 and par[cc] == 1) else XS[r, cc]))
        for r in range(n):
            for cc in range(n):
                if cls[r] != cls[cc]: assert Mf[r, cc] == 0 and St[r, cc] == 0, 'k/p mixing'
        for sub in ('k', 'p'):
            ii = [i for i in range(n) if cls[i] == sub]
            if not ii: continue
            Ms = Mf.extract(ii, ii); Ss = St.extract(ii, ii)
            s_ = sy.Symbol('s')
            E = Ms - cs * sy.eye(len(ii)) + s_ * Ss
            d = sy.expand(E.det()); pd = sy.Poly(d, s_)
            assert all(mon[0] in (0, 2) for mon in pd.monoms()), 'det not linear in u'
            A = sy.factor(pd.coeff_monomial(1)); B = sy.factor(pd.coeff_monomial(s_ ** 2))     # det = A + B s^2 = A + B u (axis g=+1)
            degs = [labs[i][1] for i in ii]
            if B != 0:
                f = sy.factor(-A / B)
                # kernel dimension at the shell for generic c: rank of E at s^2 = f
                def red(z):
                    pz = sy.Poly(sy.expand(z), s_); ev = 0; od = 0
                    for (j,), co in pz.terms():
                        if j % 2 == 0: ev += co * f ** (j // 2)
                        else: od += co * f ** (j // 2)
                    return sy.simplify(ev) != 0 or sy.simplify(od) != 0
                adjnz = any(red(z) for z in E.adjugate())
                shells.append(dict(sector='form L^%d(W) [deg %s]' % (m, ','.join(map(str, degs))), kind='form', m=m, sub=sub, mult=math.comb(13, m), f=f, A=A, B=B,
                                   size=len(ii), kerdim1=adjnz, Ms=Ms, Ss=Ss, ii=ii))
            else:
                for mu, mult_ in Ms.eigenvals().items():
                    algebraic.append(dict(sector='form L^%d(W) [deg %s]' % (m, ','.join(map(str, degs))), mu=mu, mult=math.comb(13, m) * mult_, sub=sub))
            # cross-check with the negative-norm axis: same A, and B -> -B in s^2 (u = -s^2)
            F2 = form2[m]; XS2 = tosym(F2['XS']); XN2, XNp2 = tosym(F2['XN']), tosym(F2['XNp'])
            Mf2 = (2 * XN2 + XNp2) / 3 if theory == 'I' else XN2
            St2 = sy.Matrix(n, n, lambda r, cc: (-XS2[r, cc] if (par[r] == 0 and par[cc] == 1) else XS2[r, cc]))
            E2 = Mf2.extract(ii, ii) - cs * sy.eye(len(ii)) + s_ * St2.extract(ii, ii)
            pd2 = sy.Poly(sy.expand(E2.det()), s_)
            checks.append(sy.simplify(pd2.coeff_monomial(1) - A) == 0 and sy.simplify(pd2.coeff_monomial(s_ ** 2) + B) == 0)
    return shells, algebraic, all(checks)

def sign_chart(f, pts):
    return [int(sy.sign(f.subs(cs, x))) for x in pts]

for theory in ('I', 'II'):
    shells, algebraic, cov = build(theory)
    P(''); P('=' * 100); P('THEORY %s  (%s)' % (theory, 'action-first: M = n_E x0 (Hess1 - c)' if theory == 'I' else 'equation-first: Lambda = i sigma + n_E x0 (N1 - c)'))
    P('covariance check (determinant depends on p only through u = g(p,p); positive- and negative-norm axes agree):', cov)
    P('every shell is a simple root (det of its sub-block is linear in u) with 1-dim kernel in the multiplicity space for generic c:',
      all(s.get('kerdim1', True) for s in shells))
    P('number of shells: %d ; total multiplicity (states): %d  (= rank sigma / 2 = 61425: %s)' % (len(shells), sum(s['mult'] for s in shells), sum(s['mult'] for s in shells) == 61425))
    P('algebraic (non-propagating) directions, total: %d ; shells x 2 + algebraic = %d (dim V = %d)' % (sum(a['mult'] for a in algebraic), 2 * sum(s['mult'] for s in shells) + sum(a['mult'] for a in algebraic), DIM))
    # critical values of c
    crit = set()
    for s in shells:
        num, den = sy.fraction(sy.together(s['f']))
        for poly in (num, den):
            for r in sy.Poly(poly, cs).real_roots() if sy.Poly(poly, cs).degree() > 0 else []:
                crit.add(sy.nsimplify(r))
    for a in algebraic: crit.add(sy.nsimplify(a['mu']))
    crit.add(sy.Integer(312))
    crit = sorted(crit)
    P('critical values of c (zeros/poles of shell functions, algebraic eigenvalues, flat limit 312):')
    P('   ', ', '.join(str(x) for x in crit))
    P('   all rational:', all(x.is_Rational for x in crit))
    P('')
    P('SHELL TABLE   u/x0^2 = f(c)   (this eps; physical range %s)' % ('c < 312' if eps == 1 else 'c > 312'))
    P('  sector | algebra part | multiplicity | f(c) | f(312) [flat limit] | f at c -> -inf (T0 -> 0 limit: f/c^2)')
    for s in shells:
        f = s['f']; lim = sy.limit(f / cs ** 2, cs, -sy.oo)
        P('  %-34s | %s | %6d | %s | %s | %s' % (s['sector'], s['sub'], s['mult'], f, f.subs(cs, 312), lim))
    P('')
    P('ALGEBRAIC DIRECTIONS (no shell; M-eigenvalue n_E x0 (mu - c); generic kernel of the pencil at EVERY non-null p iff c = mu)')
    agg = {}
    for a in algebraic: agg.setdefault(a['mu'], []).append(a)
    for mu in sorted(agg):
        P('  mu = %-7s : excess kernel dimension per non-null p = %6d : %s' % (mu, sum(a['mult'] for a in agg[mu]), '; '.join('%s (%s) x%d' % (a['sector'], a['sub'], a['mult']) for a in agg[mu])))
    # sign charts
    pts = []
    ext = [crit[0] - 10] + crit + [crit[-1] + 10]
    for a, b in zip(ext[:-1], ext[1:]): pts.append(sy.nsimplify((a + b) / 2))
    P('')
    P('SIGN CHART of f(c) on the intervals between consecutive critical values (sample point per interval):')
    P('   sample c:', ', '.join(str(x) for x in pts))
    for s in shells:
        s['chart'] = sign_chart(s['f'], pts)
        P('  %-34s %s : %s' % (s['sector'], s['sub'], ''.join('+' if x > 0 else '-' if x < 0 else '0' for x in s['chart'])))
    P('  K3 (u > 0 for every shell), physical range only:')
    good = []; npos = {}
    for i, x in enumerate(pts):
        if (eps == 1 and x >= 312) or (eps == -1 and x <= 312): continue
        if all(s['chart'][i] > 0 for s in shells): good.append((ext[i], ext[i + 1]))
        npos[(str(ext[i]), str(ext[i + 1]))] = (sum(s['mult'] for s in shells if s['chart'][i] > 0), sum(s['mult'] for s in shells if s['chart'][i] < 0))
    P('    c-intervals where ALL shells have u>0: %s' % (good if good else 'NONE'))
    P('    (states with u>0, states with u<0) per c-interval:')
    for kk, vv in npos.items(): P('        c in (%s, %s): %s' % (kk[0], kk[1], vv))
    # K3 restricted: which shells pass on the two half-lines
    data_theory = (shells, algebraic, crit, pts, ext)
    if theory == 'I': TI = data_theory
    else: TII = data_theory

# ---------------- residues (theory I): exact at sample c in each interval, both axes, both real forms
P(''); P('=' * 100)
shells, algebraic, crit, pts, ext = TI
P('RESIDUE FORMS (theory I). For a shell with kernel = one irreducible stabiliser representation, residue form = r * (invariant form).')
P(' Inertia (n+,n-) of the residue form summed over the whole shell, real form u(64,64); gl(128,R) flips p-type shells.')
shells, algebraic, crit, pts, ext = TI
def residue_generic(Ms, Ss, Gr, par, s2, sc):
    """E = Ms + s Ss (c already subtracted), Gr reduced Gram, par parity list; returns sign of d/du of the vanishing eigenvalue of Gr E."""
    pe = [i for i, t in enumerate(par) if t == 0]; po = [i for i, t in enumerate(par) if t == 1]
    Mee = Ms.extract(pe, pe); Moo = Ms.extract(po, po); Seo = Ss.extract(pe, po); Soe = Ss.extract(po, pe)
    Ge = Gr.extract(pe, pe); Go = Gr.extract(po, po)
    assert (Gr.extract(pe, po)).is_zero_matrix and Ms.extract(pe, po).is_zero_matrix
    assert ((Gr * Ms) - (Gr * Ms).T).is_zero_matrix and ((Gr * Ss) - (Gr * Ss).T).is_zero_matrix, 'pencil not symmetric'
    if Mee.det() != 0:
        Sch = Moo - s2 * Soe * Mee.inv() * Seo
        ker = Sch.nullspace(); assert len(ker) == 1
        to = ker[0]; dS = -(Soe * Mee.inv() * Seo) * sc
        val = (to.T * Go * dS * to)[0, 0]
    else:
        Sch = Mee - s2 * Seo * Moo.inv() * Soe
        ker = Sch.nullspace(); assert len(ker) == 1
        te = ker[0]; dS = -(Seo * Moo.inv() * Soe) * sc
        val = (te.T * Ge * dS * te)[0, 0]
    return int(sy.sign(val))
def residue_sign(s, cval, axis):
    form, hook = data[axis]; sc = sig[axis]
    u0 = s['f'].subs(cs, cval); s2 = u0 * sc
    assert s2 > 0
    if s['kind'] == 'hook':
        H = hook[s['k']]; XS = tosym(H['XS']); par = s['par']
        XN, XNp = tosym(H['XN']), tosym(H['XNp']); Mh = (2 * XN + XNp) / 3
        St = sy.Matrix(2, 2, lambda r, cc: (-XS[r, cc] if (par[r] == 0 and par[cc] == 1) else XS[r, cc]))
        Gr = sy.Matrix(H['gref'])
        r = residue_generic(Mh - cval * sy.eye(2), St, Gr, par, s2, sc)
        return r * int(sy.sign(Gr[0, 0]))          # relative to "G on the p-free copy"
    F = form[s['m']]; labs = F['labs']; n = len(labs); par = [d % 2 for (_, d) in labs]; ii = s['ii']
    XS = tosym(F['XS']); XN, XNp = tosym(F['XN']), tosym(F['XNp']); Mf = (2 * XN + XNp) / 3
    St = sy.Matrix(n, n, lambda r, cc: (-XS[r, cc] if (par[r] == 0 and par[cc] == 1) else XS[r, cc]))
    Gr = sy.Matrix(F['gref']['u']).extract(ii, ii)
    return residue_generic(Mf.extract(ii, ii) - cval * sy.eye(len(ii)), St.extract(ii, ii), Gr, [par[t] for t in ii], s2, sc)
form_p, hook_p = data[cpos]; form_n, hook_n = data[cneg]
P(' weight-sign counts of the invariant form on L^m(W), u-form: positive-norm p (W of signature (7,6)) / negative-norm p (W = (8,5)):')
for m in sorted(form_p): P('    m=%2d: %s / %s' % (m, form_p[m]['cnt']['u'], form_n[m]['cnt']['u']))
P(' inertia of G on the p-free copy of H_k(W), u-form: positive-norm p / negative-norm p:')
for k in sorted(hook_p): P('    k=%2d: %s / %s' % (k, hook_p[k]['inert']['u'], hook_n[k]['inert']['u']))
P('')
P(' residue inertia per shell at sample couplings (exact):  [axis used: + if u>0, - if u<0]')
samples = [sy.Rational(c_) for c_ in (('-1000', '-100', '-30', '100', '250', '311') if eps == 1 else ('313', '400', '700', '5000'))]
for cval in samples:
    rho = sy.Rational(15, 2) / abs(312 - cval)
    P('  --- eps=%+d, c = %s  (rho = L x0^2 = %s)' % (eps, cval, rho))
    tot = {'u': [0, 0], 'gl': [0, 0], 'k': [0, 0]}
    for s in shells:
        fval = s['f'].subs(cs, cval)
        if fval.has(sy.oo, sy.zoo, sy.nan) or fval == 0: continue
        axis = cpos if fval > 0 else cneg
        r = residue_sign(s, cval, axis)
        base = data[axis][1][s['k']]['inert']['u'] if s['kind'] == 'hook' else data[axis][0][s['m']]['cnt']['u']
        ine = tuple(base) if r > 0 else (base[1], base[0])
        tot['u'][0] += ine[0]; tot['u'][1] += ine[1]
        if s['sub'] == 'k':
            tot['k'][0] += ine[0]; tot['k'][1] += ine[1]; tot['gl'][0] += ine[0]; tot['gl'][1] += ine[1]
        else:
            tot['gl'][0] += ine[1]; tot['gl'][1] += ine[0]
        P('     %-34s %s  u = %-24s (%+.5g)  residue inertia %s' % (s['sector'], s['sub'], fval, float(fval), ine))
    P('     totals over shells: u(64,64) %s ; gl(128,R) %s ; so(64,64) part only %s' % (tuple(tot['u']), tuple(tot['gl']), tuple(tot['k'])))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s3b_eps%d.txt' % eps, 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
