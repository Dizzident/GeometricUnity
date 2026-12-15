#!/usr/bin/env python3
"""VERIFIER 682 item 5: the simple branch T ~ -c/kappa at large kappa (table-free float): on-shell block indices at kappa = 100, 25 and a
continuation downwards; pairing's own index for comparison. usage: v5_branch.py r"""
import sys
sys.dont_write_bytecode = True
import numpy as np
import lib682f
F = lib682f.Fast(); r = float(sys.argv[1]) if len(sys.argv) > 1 else 0.0
ORD = ('p,P-', 'p,P+', 'k,P+', 'k,P-')
print('member r = %g. pairing index per block (inertia(P_b) - inertia(P_b on ker antisym)):' % r)
for nm in ORD:
    d = F.B[nm]; Z, Y, rk = F.Z(nm, r); e = np.linalg.eigvalsh(d['P']); ez = np.linalg.eigvalsh(Z.T @ d['P'] @ Z)
    print('   %-4s inertia P (%d,%d) on kernel (%d,%d) index (%d,%d)' % (nm, (e > 0).sum(), (e < 0).sum(), (ez > 0).sum(), (ez < 0).sum(), (e > 0).sum() - (ez > 0).sum(), (e < 0).sum() - (ez < 0).sum()))
for sgn in (1, -1):
    kap = 100.0 * sgn; T = -(F.c0 + r * F.cO) / kap; prev = None
    ks = [100, 80, 60, 50, 40, 30, 25, 20, 16, 14, 13, 12.5, 12, 11, 10, 9, 8, 7.5, 7, 6.5, 6, 5.5, 5, 4.5, 4, 3.5, 3, 2.5, 2, 1.5, 1, 0.5]
    for k in ks:
        kap = k * sgn
        # continuation in small sub-steps
        k0 = prev if prev is not None else kap
        for kk in np.linspace(k0, kap, 21)[1:] if prev is not None else [kap]:
            T, ok = F.newton(T, kk, r)
            if not ok: break
        prev = kap
        if not ok: print('  kappa %7.2f: Newton failed, stop' % kap); break
        res = np.abs(F.G(T, kap, r)).max(); a = F.all_index(T, kap, r)
        mins = [min(a[nm]['index']) for nm in ORD]
        print('  kappa %7.2f |T|max %.4f |T + c/kappa|max %.2e res %.1e : ' % (kap, np.abs(T).max(), np.abs(T + (F.c0 + r * F.cO) / kap).max(), res) + ' '.join('%s %s' % (nm, a[nm]['index']) for nm in ORD)
              + ' ; minority %s ; min|eig| K %.1e kernel %.1e' % (mins, min(a[nm]['mK'] for nm in ORD), min(a[nm]['mZ'] for nm in ORD)))
