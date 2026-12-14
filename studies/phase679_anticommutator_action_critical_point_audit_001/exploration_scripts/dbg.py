import sys, pickle, numpy as np
from fractions import Fraction as Fr
import g680, cert680
mb = g680.load_member(Fr(0)); U, G, Gr = g680.systems(mb); S = G
a1 = pickle.load(open(g680.HERE + 'a1_0_1.pkl', 'rb')); piv = a1['W']['G']; W = g680.restrict(S, piv); m = W.m; C = cert680.Certifier(W)
ch = pickle.load(open(g680.HERE + 'chain_0_1_G.pkl', 'rb')); certs = ch['certs']; c_ = certs[-1]
print('last certs: k0, h, rho, Ru, nT, detsign')
for c in certs[-6:]: print(float(c['k0']), float(c['h']), float(c['rho']), float(c['Ru']), c['nT'], c['detsign'])
end = c_['k0'] - c_['h']
T = np.array([float(Fr(int(a), 2 ** cert680.PT)) for a in c_['t']])
for dk in (1e-3, 1e-4, 1e-5, 1e-6):
    k0 = float(end) - 0.85 * dk
    Tn, ok = C.newton(T.copy(), k0)
    res = C.certify(k0, Tn)
    J = W.J(Tn, k0); sv = np.linalg.svd(J, compute_uv=False)
    print('dk', dk, 'newton ok', ok, '|T|', np.linalg.norm(Tn), 'cert', None if res is None else (float(res['h']), float(res['rho']), float(res['Ru']), res['detsign']), 'smin', sv[-1], sv[-2], 'detsign', np.linalg.slogdet(J)[0])
    if res is not None:
        print('   covers end:', res['k0'] + res['h'] >= end, ' same_zero:', cert680.same_zero(certs[-1], res, end), cert680.same_zero(res, certs[-1], end))
# scan det sign along kappa
for k in np.linspace(float(end) + 0.02, float(end) - 0.02, 21):
    Tn, ok = C.newton(T.copy(), k); J = W.J(Tn, k); sv = np.linalg.svd(J, compute_uv=False)
    print('kappa %.5f ok %s |T| %.6f smin %.3e detsign %d' % (k, ok, np.linalg.norm(Tn), sv[-1], np.linalg.slogdet(J)[0]))
