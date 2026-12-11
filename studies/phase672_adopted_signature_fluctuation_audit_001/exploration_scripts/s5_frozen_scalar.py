#!/usr/bin/env python3
"""x673 S5: flat-frozen pencil E(p) = kappa + i sigma(p) for the anticommutator symbol sigma = sigma_E3A (and, through the exact conjugation
t -> t Om^ checked in S5b, for the commutator member E3C at T = 0), signature (7,7), Clifford convention eps (default +1 = x672's).
Exact reduction to stabiliser types for p = s theta_c (x667 machinery: form types L^m(W), m = 0..13, and hook pairs k = 1..12).
For each type: exact characteristic polynomial of the reduced sigma; shells; Krein sign = exact inertia of the gl form on ker(sigma^2 + nu^2) (reading R4).
usage: s5_frozen_scalar.py [eps]"""
import sys, time, math
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x667')
from fractions import Fraction as Fr
import numpy as np, sympy as sy
import cl, blocks, types13
from cl import NAX, NM
eps = int(sys.argv[1]) if len(sys.argv) > 1 else 1
sig = [1] * 7 + [-1] * 7
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
P('=== x673 S5 flat-frozen scalar pencil kappa + i sigma_E3A(p), signature (7,7), eps %+d' % eps)
C = cl.Cl(sig, eps); Ginv = C.ginv_diag(); G = C.G_up('gl').astype(np.int64)
x = sy.symbols('x'); kap, u = sy.symbols('kappa u')
tosym = lambda X: sy.Matrix([[sy.Rational(v.numerator, v.denominator) for v in r] for r in X])
from math import comb
for c_ax in (0, 13):
    sc = sig[c_ax]
    S = (Ginv @ C.S_tilde(c_ax)).tocsr()
    groups = blocks.groups_for_axes([c_ax]); AS, idx = blocks.block_array(S, groups)
    types = {}
    for gi, (K0, classes) in enumerate(groups): types.setdefault(blocks.type_of(K0, sig, [c_ax]), []).append(gi)
    P(''); P('##### p = s theta_%d, g(p,p) = %+d s^2 ; %d signature types of blocks' % (c_ax, sc, len(types)))
    formred = {}; hookred = {}; consistent = True; antis = True
    for ty, gl_ in sorted(types.items()):
        gi = gl_[0]; K0 = groups[gi][0]; m = bin(K0).count('1'); idxrow = idx[gi]
        fv = types13.form_vectors(C, K0, c_ax); Vm = [types13.to_local(v, idxrow) for (_, _, v) in fv]
        XS = blocks.restrict(AS[gi].tolist(), Vm); Gb = G[idxrow]
        Gred = [[sum(Vm[i][t] * int(Gb[t]) * Vm[j][t] for t in range(len(idxrow))) for j in range(len(Vm))] for i in range(len(Vm))]
        GS = tosym(Gred) * tosym(XS); antis = antis and (GS + GS.T == sy.zeros(*GS.shape))
        key = tuple(map(tuple, XS))
        formred.setdefault(m, {})[ty] = (key, Gred)
        for (k, h, hp) in types13.hook_pairs(C, K0, c_ax, G):
            Vh = [types13.to_local(h, idxrow), types13.to_local(hp, idxrow)]
            XhS = blocks.restrict(AS[gi].tolist(), Vh)
            Gh = [[sum(Vh[i][t] * int(Gb[t]) * Vh[j][t] for t in range(len(idxrow))) for j in range(2)] for i in range(2)]
            hookred.setdefault(k, {})[(ty, m)] = (tuple(map(tuple, XhS)), Gh)
    P('gl form: G sigma antisymmetric on every reduced form block:', antis)
    shells = {}       # nu2 (sigma^2 eigenvalue) -> [multiplicity (pairs), n_plus, n_minus]
    zero_mult = 0
    def analyse(XS, Gred, mult, label):
        global zero_mult
        Xs = tosym(XS); n_ = Xs.shape[0]
        X2 = Xs * Xs
        info = []
        for fac, e_ in sy.factor_list(X2.charpoly(x).as_expr())[1]:
            pf = sy.Poly(fac, x)
            assert pf.degree() == 1, 'irrational eigenvalue of sigma^2: %s' % fac
            lam2 = -pf.coeff_monomial(1) / pf.coeff_monomial(x)
            if lam2 == 0: zero_mult += e_ * mult; info.append('0^%d' % e_); continue
            assert e_ % 2 == 0
            ker = (X2 - lam2 * sy.eye(n_)).nullspace()
            semis = (len(ker) == e_)
            Gs_ = tosym(Gred)
            Gk = [[Fr(int((a.T * Gs_ * b)[0].p), int((a.T * Gs_ * b)[0].q)) for b in ker] for a in ker]
            ine = cl.inertia_q(Gk)
            d = shells.setdefault(lam2, [0, 0, 0, True, set()])
            d[0] += e_ // 2 * mult; d[1] += ine[0] // 2 * mult; d[2] += ine[1] // 2 * mult; d[3] = d[3] and semis and ine[2] == 0
            d[4].add('+' if ine[1] == 0 else '-' if ine[0] == 0 else '+-')
            info.append('(%s)^%d[G %s]' % (lam2, e_ // 2, ine))
        return ' '.join(info)
    P(' form types L^m(W): m | #blocks C(13,m) split by signature type | char poly of sigma(theta_c) restricted, with G-inertia on each ker(sigma^2 - lam)')
    for m in sorted(formred):
        seen = {}
        for ty, (key, Gred) in sorted(formred[m].items()):
            mult = comb(7 - (1 if sc > 0 else 0), ty[0]) * comb(7 - (1 if sc < 0 else 0), ty[1])
            s_ = analyse(key, Gred, mult, 'form m=%d' % m)
            seen.setdefault(s_, []).append((ty, mult))
        for s_, lst in seen.items(): P('   m=%2d | %s | %s' % (m, ' '.join('%s:%d' % (t_, mu) for t_, mu in lst), s_))
    P(' hook pairs k: (2 x 2 blocks, basis h, Gamma_p h)')
    for k in sorted(hookred):
        seen = {}
        for (ty, m), (key, Gh) in sorted(hookred[k].items()):
            nb = comb(7 - (1 if sc > 0 else 0), ty[0]) * comb(7 - (1 if sc < 0 else 0), ty[1])
            mult = nb * ((12 - m) if k == m + 1 else (m - 1))
            s_ = analyse(key, Gh, mult, 'hook k=%d' % k)
            seen.setdefault(s_, []).append(mult)
        for s_, lst in seen.items(): P('   k=%2d | pairs %d | %s' % (k, sum(lst), s_))
    tot = 2 * sum(d[0] for d in shells.values()) + zero_mult
    P(' total dimension accounted: %d (must be 229376) ; zero eigenvalue multiplicity %d ; rank-type count 2 x sum = %d' % (tot, zero_mult, tot - zero_mult))
    P(' eigenvalues lam of sigma(theta_c)^2 | multiplicity (pairs) | G-inertia summed (n+, n-) | semisimple & nondegenerate | sign pattern over types | shell: kappa^2 + lam' + (' * (-u)' if sc > 0 else ' * u') + ' = 0')
    for lam2 in sorted(shells, key=lambda q: abs(q)):
        d = shells[lam2]
        # sigma(p)^2 = lam2 * s^2 = lam2 * u / sc ; pencil det factor kappa^2 + lam2 u / sc  -> shell u = - sc kappa^2 / lam2
        P('   lam = %5s | %6d | (%d, %d) | %s | %s | u_shell = %s kappa^2' % (lam2, d[0], d[1], d[2], d[3], sorted(d[4]), sy.Rational(-sc) / lam2))
P('done %.0fs' % (time.time() - t0))
open('out_s5_frozen_scalar_eps%d.txt' % eps, 'w').write('\n'.join(out) + '\n')
