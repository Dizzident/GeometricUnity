import pickle, numpy as np, poly, sys
S = poly.Sys('1_2'); n = S.n
d = pickle.load(open('multi_1_2_kP_100_0.pkl', 'rb'))
for idx, T, sv in d['sols']:
    nz = np.nonzero(np.abs(T) > 1e-9)[0]
    if len(nz) < 20:
        print('sparse solution at kappa=100:')
        for i in nz: print('  basis %3d deg %2d leg %d tri %s pivval %d  value %.15f' % (idx[i], S.deg[idx[i]], S.leg[idx[i]], S.meta[idx[i]]['tri'], S.meta[idx[i]]['pivval'], T[i]))
b = pickle.load(open('branch_1_2.pkl', 'rb'))
for (kap, nT, mx, s1, s2, T) in b['log'][:400:12]:
    print('kappa %10.4f |T| %.5f nnz %d smin %.2e' % (kap, nT, int((np.abs(T) > 1e-10).sum()), s1))
