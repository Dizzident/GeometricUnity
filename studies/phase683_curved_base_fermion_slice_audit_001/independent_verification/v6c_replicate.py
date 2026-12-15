# Diagnose the weight-fraction disagreement: replicate the study's float recipe (read from its Ode.cs AFTER my own result),
# then vary only the tail treatment.
import numpy as np
from scipy.integrate import solve_ivp
def rhs(t,y,eps):
    u=np.exp(-t); z=np.exp(-t/2); r3=np.sqrt(3); a1=eps*(99-132*u); a9=eps*(105-120*u)
    return [a1*y[0]+r3*y[1], -r3*y[0]-a9*y[1]+2*z*y[2], -2*z*y[1]+a9*y[2]]
for eps in [0.01483982806626026,0.007970759906031618,0.005454883934604153]:
    umax=max(40/(120*eps),4*(2/(120*eps))**2,30.0)
    for tend in [9.0, 40.0, 150.0]:
        sol=solve_ivp(rhs,[-np.log(umax),tend],[0,1,0],args=(eps,),rtol=1e-12,atol=1e-30,dense_output=True,method='DOP853')
        t=np.linspace(-np.log(umax),tend,400001); y=sol.sol(t); w=(y**2).sum(axis=0)
        tot=np.trapezoid(w,t); m=(t>-np.log(1.2))&(t<=-np.log(0.5)); win=np.trapezoid(w[m],t[m])
        tail=w[-1]/(6*eps)
        m9=t>9; beyond9=np.trapezoid(w[m9],t[m9])+tail if tend>9 else tail
        print(f"eps={eps:.6f} tEnd={tend:6.1f} window/(tot+tail)={win/(tot+tail):.4f}  window/tot_no_tail={win/tot:.4f}  far-tail(u<e^-9) fraction={beyond9/(tot+tail):.4f}  w(tEnd)={w[-1]:.3e}")
