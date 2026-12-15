#!/usr/bin/env python3
"""VERIFIER 682 item 4, from the ZERO side: on the zero set G(T,kappa,r) = 0 (59 equalities, 61 unknowns) maximise the slack s of the
chamber constraints of a TARGET chamber (nK, nZ) of the block (definite index (0,rank): nK - nZ = rank; (rank,0): nK = nZ):
   max s  s.t.  G(x) = 0,  c_i(x) >= s.   s > 0 at G = 0  <=>  a critical point with a definite block.
SLSQP. usage: v4c_zero.py zerofile.npy block sign(+1: (rank,0) / -1: (0,rank)) [vary_r 1]"""
import sys
sys.dont_write_bytecode = True
import numpy as np, scipy.optimize as so
import lib682f, lib682v as L, lib682c as C
F = lib682f.Fast(); x0 = np.load(sys.argv[1]); NM = sys.argv[2]; sign = int(sys.argv[3]); vary_r = bool(int(sys.argv[4])) if len(sys.argv) > 4 else True
T0, k0, r0 = x0[:59], x0[59], x0[60]; T0, ok = F.newton(T0.copy(), k0, r0)
a0 = F.index(NM, T0, k0, r0); nb = len(a0['eK']); kz = len(a0['eZ']); rank = nb - kz
print('zero: kappa %.6f r %.6f max|G| %.2e ; block %s index %s K%s Z%s ; all: %s' % (k0, r0, np.abs(F.G(T0, k0, r0)).max(), NM, a0['index'], a0['inK'], a0['inZ'], F.fmt(T0, k0, r0)))
best = None
for nZ in range(kz + 1):
    nK = nZ + rank if sign < 0 else nZ
    ch = C.Chamber(F, NM, nK, nZ, vary_r=vary_r); ch.r_fixed = r0
    x = np.concatenate([T0, [k0]] + ([[r0]] if vary_r else [])); nx = len(x)
    c0 = ch.cons(x, grad=False)[0]; z = np.concatenate([x, [c0.min()]])
    def obj(z): return -z[-1]
    def dobj(z): g = np.zeros(len(z)); g[-1] = -1; return g
    def ceq(z): return ch.Gx(z[:nx])
    def jeq(z): return np.hstack([ch.Jx(z[:nx]), np.zeros((59, 1))])
    def cin(z): return ch.cons(z[:nx], grad=False)[0] - z[-1]
    def jin(z): Jc = ch.cons(z[:nx])[1]; return np.hstack([Jc, -np.ones((Jc.shape[0], 1))])
    # trust region via bounds around the current point is not used; SLSQP restarts
    for rep in range(8):
        res = so.minimize(obj, z, jac=dobj, constraints=[dict(type='eq', fun=ceq, jac=jeq), dict(type='ineq', fun=cin, jac=jin)], method='SLSQP', options=dict(maxiter=300, ftol=1e-12))
        ok_eq = np.abs(ceq(res.x)).max() < 1e-8
        if ok_eq and res.x[-1] >= z[-1] - 1e-12:
            adv = res.x[-1] - z[-1]; z = res.x
            if adv < 1e-9: break
        else: break
        if z[-1] > 0: break
    x = z[:nx]; T, kap, r = ch.unpack(x); Tn, okn = F.newton(T.copy(), kap, r); a = F.index(NM, Tn, kap, r); cc = ch.cons(np.concatenate([Tn, x[59:]]), grad=False)[0]
    print('target chamber nK %2d nZ %2d: start slack %.5f -> end slack %.6f (true min constraint after Newton polish %.6f) ; max|G| %.1e ; kappa %.5f r %.5f ; index there %s K%s Z%s ; SLSQP status %d ; |T - T0| %.4f' % (
        nK, nZ, c0.min(), z[-1], cc.min(), np.abs(F.G(Tn, kap, r)).max(), kap, r, a['index'], a['inK'], a['inZ'], res.status, np.linalg.norm(Tn - T0)))
    sys.stdout.flush()
    if cc.min() > 0 and np.abs(F.G(Tn, kap, r)).max() < 1e-10:
        print('*** DEFINITE ZERO CANDIDATE ***'); np.save(L.HERE + 'CANDIDATE_%s_%d_%d.npy' % (NM.replace(',', ''), nK, nZ), np.concatenate([Tn, [kap, r]]))
        print('    blocks:', F.fmt(Tn, kap, r))
