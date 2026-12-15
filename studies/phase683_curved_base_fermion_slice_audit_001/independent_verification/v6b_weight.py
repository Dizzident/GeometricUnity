# Item 3: profile and weight fractions of the both-ends solution at eps_k (sigma=+1 block, other Clifford sign).
import mpmath as mp, numpy as np, sys
WGT=np.array([float(q) for q in sys.argv[1:4]])
from v3_ode import *
mp.mp.dps=40
eps_list=["0.0148398280662602600608756491699041174","0.00797075990603161763432179396508494778","0.00545488393460415349575484343560379509"]
for es in eps_list:
    eps=mp.mpf(es); F=mp.mp
    # regular side: Frobenius coefficients
    N0,N1,N2=mats(eps,F); a1=99*eps; a9=105*eps
    x=-(a9-a1)/2+mp.sqrt(mp.mpc(((a9-a1)/2)**2-(3-a1*a9))); rho=-2*x
    cs_=[[mp.sqrt(3),x-a1,0]]; cm1=[0,0,0]
    for n in range(1,90):
        M=[[ (rho+n)*(i==j)+2*N0[i][j] for j in range(3)] for i in range(3)]
        rhs=[-2*(a+b) for a,b in zip(mv(N1,cs_[-1]),mv(N2,cm1))]
        cm1=cs_[-1]; cs_.append(solve3(M,rhs,F))
    C=np.array([[complex(q) for q in c] for c in cs_])   # n x 3
    # inward side, recorded on a tau grid: tau from tau_min<0 up to 0
    Z=mp.sqrt(1+40*2.31/(240*eps)); taumin=-2*mp.log(Z); dt=mp.mpf(1)/200
    npts=int(mp.ceil(-taumin/dt)); taus=[-k*dt for k in range(npts,-1,-1)]
    v=[mp.mpf(0),mp.mpf(1),mp.mpf(0)]; rec=[]; lognorm=mp.mpf(0)
    zc=mp.exp(-taus[0]/2)
    for t in taus[1:]:
        zn=mp.exp(-t/2); v=tstep(eps,zc,zn-zc,v,F,30); zc=zn
        s=max(abs(q) for q in v); v=[q/s for q in v]; lognorm+=mp.log(s)
        rec.append((float(t),float(lognorm),[float(q) for q in v]))
    wend=v; 
    # match at z=1: wend = alpha*Re(phi)+beta*Im(phi) (least squares; residual = quality of the eigenvalue)
    ph=C.sum(axis=0); A=np.array([ph.real,ph.imag]).T; wv=np.array([float(q) for q in wend])
    co,res,_,_=np.linalg.lstsq(A,wv,rcond=None); print("eps",es[:14],"match residual",np.linalg.norm(A@co-wv))
    cc=co[0]-1j*co[1]   # Re(cc*phi) = co0 Re phi + co1 Im phi
    L0=rec[-1][1]
    tin=np.array([r[0] for r in rec]); pin=np.array([r[2] for r in rec])*np.exp(np.array([r[1] for r in rec])-L0)[:,None]
    # regular side tau in (0, T]
    T=60/(6*float(eps)); tout=np.arange(0.005,T,0.005); zz=np.exp(-tout/2)
    pw=zz[:,None]**np.arange(C.shape[0])[None,:]
    phz=(pw@C)*np.exp(complex(rho)*np.log(zz))[:,None]
    pout=(cc*phz).real
    tau=np.concatenate([tin,tout]); P=np.concatenate([pin,pout]); dens=(P**2*WGT[None,:]).sum(axis=1)
    u=np.exp(-tau); tot=np.trapezoid(dens,tau)
    m=(u>0.5)&(u<1.2); frac=np.trapezoid(dens[m],tau[m])/tot
    m2=(u<np.exp(-9)); frac2=np.trapezoid(dens[m2],tau[m2])/tot
    m3=(u>1.2); frac3=np.trapezoid(dens[m3],tau[m3])/tot
    print("   weight fraction in 0.5<u<1.2:",round(frac,4)," in u<e^-9:",round(frac2,4)," in u>1.2:",round(frac3,4)," peak density at u=",u[np.argmax(dens)])
