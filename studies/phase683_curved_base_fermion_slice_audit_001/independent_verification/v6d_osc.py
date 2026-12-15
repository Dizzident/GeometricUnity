import numpy as np
from scipy.integrate import solve_ivp
from v6c_replicate import rhs
eps=0.01483982806626026
sol=solve_ivp(rhs,[-np.log(30.0),14],[0,1,0],args=(eps,),rtol=1e-13,atol=1e-30,dense_output=True,method='DOP853')
for t in np.arange(5,14.01,0.5):
    y=sol.sol(t); w=(y**2).sum(); print(f"tau={t:5.1f}  w*exp(6 eps tau)/1e35 = {w*np.exp(6*eps*t)/1e35:.4f}")
# exact tail beyond tau=9 by quadrature to 14 plus averaged asymptote
t=np.linspace(-np.log(30.0),14,600001); y=sol.sol(t); w=(y**2).sum(axis=0)
m=(t>-np.log(1.2))&(t<=-np.log(0.5)); win=np.trapezoid(w[m],t[m]); core=np.trapezoid(w[t<=9],t[t<=9])
# average of w e^{6 eps t} over the last full oscillation periods (period pi/w0)
w0=np.sqrt(3-10404*eps**2); per=np.pi/w0; mm=(t>14-2*per); avg=np.mean(w[mm]*np.exp(6*eps*t[mm]))
tail14=avg*np.exp(-6*eps*14)/(6*eps); mid=np.trapezoid(w[(t>9)],t[(t>9)])
print("window fraction with period-averaged tail:",win/(core+mid+tail14),"  far-tail fraction:",(mid+tail14)/(core+mid+tail14))
