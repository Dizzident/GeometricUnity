# Item 4 (b),(e): how the discrete set moves when the link coefficient functions are changed.
import mpmath as mp
from v3_ode import *
mp.mp.dps=30
def roots(c0,c1,lo=30.0,hi=330.0,st=0.5,maxn=4):
    f=lambda t: delta(1/mp.mpf(t), mp.mp, digits=20, nt=80, c0=c0, c1=c1)
    # start above the threshold a1*a9*eps^2 = 3
    lo=max(lo, float(mp.sqrt(mp.mpf(c0[0]*c0[1])/3))+0.02+ (0.5 if True else 0))
    out=[]; x=lo; p=f(x)
    while x<hi and len(out)<maxn:
        y=x+st; q=f(y)
        if (p>0)!=(q>0):
            r=mp.findroot(f,(mp.mpf(x),mp.mpf(y)),solver='anderson',tol=1e-18,verify=False); out.append(r)
        x,p=y,q
    return out
def show(name,c0,c1):
    r=roots(c0,c1); print(f"{name:55s} c0={c0} c1={c1} thr 1/eps*={float(mp.sqrt(mp.mpf(c0[0]*c0[1])/3)):.3f}  1/eps_k:",[mp.nstr(x,9) for x in r],flush=True)
show("standard",(99,105),(132,120))
show("trace leg merged with horizontal legs (G_tr=G_H)",(99,105),(126,114))
show("no link on the trace leg",(88.5,94.5),(120,108))
show("no curvature shift on the trace leg (G_tr=21/4)",(99,105),(120,108))
show("u-part scaled +1%",(99,105),(132*1.01,120*1.01))
show("const part scaled +1%",(99*1.01,105*1.01),(132,120))
show("const part: a1 +1% only",(99*1.01,105),(132,120))
# finite-constant drift guide (phase673 float, flat base, kappa=100): 4 kappa t = (19.2451,19.2465,13.1359)
tH,tT,t9=19.2451/4,19.2465/4,13.1359/4
a1=4*tH+2*tT+18*t9; a9=8*tH+2*tT+14*t9
show("const part replaced by kappa=100 float values (u-part kept)",(a1,a9),(132,120))
show("both parts scaled by the same kappa=100 ratios",(a1,a9),(132*a1/99,120*a9/105))
