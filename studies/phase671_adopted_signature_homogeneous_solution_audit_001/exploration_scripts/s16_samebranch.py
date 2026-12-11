import sys, pickle
from fractions import Fraction as Fr
sys.argv = ['s11_cert.py', '1_2', '15', '0.2658', '0', '0', 'none']
import s11_cert as C
tail = pickle.load(open('tail_1_2.pkl', 'rb')); wb = tail['wW']
out = []
for kq in (75.5, 76.0, 77.0):
    k0, h, rho, nT, dat = C.certify(kq, hint=1e-6)
    t = dat['t']; wi = dat['wi']
    inside = all(abs(Fr(int(t[i]), 2 ** C.PT)) + rho * Fr(int(wi[i]), 2 ** C.PW) <= wb[i] for i in range(C.m))
    out.append('kappa = %s: certified continuation ball (centre T~, radius rho_w = %.2e) lies inside the certified large-kappa box (exact check): %s  -> the continued branch IS the perturbative root' % (k0, float(rho), inside))
ivs = sorted(pickle.load(open('cert_Plow2.pkl', 'rb')) + pickle.load(open('cert_Plow.pkl', 'rb')) + pickle.load(open('cert_P.pkl', 'rb')))
end = ivs[0][0]; ok = True
for a, b, *_ in ivs:
    if a > end: ok = False
    end = max(end, b)
out.append('perturbative branch: %d certified intervals cover [%s ~ %.6f, %.4f] contiguously (exact): %s ; tail box from %s' % (len(ivs), ivs[0][0], float(ivs[0][0]), float(end), ok, tail['kW']))
print('\n'.join(out)); open('out_s16_samebranch.txt', 'w').write('\n'.join(out) + '\n')
