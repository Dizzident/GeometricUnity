# C4: multiplier route, starting from x664's standard healthy solution (constrained tau'=0), now with chi' independent.
from lib4 import *
Mv=4; kap=1
def model(t1=0,t2=0,s_nu=0,s_tau=0,mult=1,e_mu=0,wnu=1,nu_is_mult=False,with_mu=True,constrained=False):
    S=Sys(4); chi=S.ex(0,PL); nu=S.ex(1,PL); chip=S.ex(2,PR); mu=S.ex(3,PL); lam=S.tr(PR); lp=S.tr(PL)
    Gm=Matrix.hstack(Matrix([-3/sp.Integer(kap),0,0]),Matrix([4,10,0]),Matrix([0,0,1])); Gi=Gm.inv()
    b=Gi.H*Matrix([R(1,2),0,0]); A=Gi.H*sp.diag(-R(3,8),1,wnu)*Gi; m=Matrix([[R(3,4)*Mv,0,0]])*Gi
    Phi=[lam,chi,nu]
    S.vv(-1,PR,PR,pslash)
    for i in range(3):
        if b[i]!=0: S.add(b[i],Phi[i],eye(4),S.div(PR))
        for j in range(i,3):
            if A[i,j]==0: continue
            if i==j: S.add_real(A[i,i],Phi[i],pslash,Phi[i])
            else: S.add(A[i,j],Phi[i],pslash,Phi[j])
    S.vv(-1,PL,PL,pslash); S.add(R(1,2),lp,eye(4),S.div(PL)); S.add_real(-R(3,8),lp,pslash,lp)
    for i in range(3):
        if m[i]!=0: S.add(m[i],lp,eye(4),Phi[i])
    S.vv(-Mv,PL,PR,eye(4))
    if constrained: return S
    taup=lp+chip; tau=lam+chi
    if t1: S.add_real(t1,taup,pslash,taup)
    if t2: S.add(t2,taup,eye(4),S.div(PL))
    if s_nu: S.add(s_nu,taup,eye(4),nu)
    if s_tau: S.add(s_tau,taup,eye(4),tau)
    if with_mu and mult: S.add(mult,taup,eye(4),mu)
    if e_mu: S.add_real(e_mu,mu,pslash,mu)
    return S
print("== C4 reference: x664 standard solution, tau'=0 by decree");                  show("ref",model(constrained=True),verbose=False)
print("== 4a: chi' independent + multiplier mu (no mu kinetic), no other tau' words"); show("4a",model(),verbose=False)
print("== 4b: as 4a plus tau' kinetic words and the nu-tau', tau-tau' mass terms");   show("4b",model(t1=R(2,3),t2=R(1,3),s_nu=2,s_tau=-3),verbose=False)
print("== 4c: mu acquires a kinetic term (nothing forbids it: mu ~ S+ like nu, tau)")
for e,t1 in ((1,1),(1,0),(R(1,10),1),(-1,1),(1,-1)):
    c=show(f"4c e_mu={e} t1={t1}",model(t1=t1,e_mu=e),verbose=False); print("        hel1/2:",[d[3] for d in c['desc'] if d[0]=='1/2'])
print("== 4d: no mu; nu itself is the multiplier (nu-tau' coupling, nu kinetic term removed) ")
c=show("4d wnu=0",model(with_mu=False,s_nu=2,wnu=0,t1=0),verbose=False); print("        hel1/2:",[d[3] for d in c['desc'] if d[0]=='1/2'])
print("== 4e: no mu, no decree: tau' dynamic with nu-tau' mass (nu keeps kinetic term), t1 = tau' kinetic")
for t1,s in ((1,2),(-1,2),(1,-3)):
    c=show(f"4e t1={t1} s_nu={s}",model(with_mu=False,s_nu=s,t1=t1),verbose=False); print("        hel1/2:",[d[3] for d in c['desc'] if d[0]=='1/2'])
print("== 4f: no mu, no mass for tau' at all, tau' kinetic only (tau' massless, opposite handedness): signed count 2-1")
c=show("4f",model(with_mu=False,t1=1),verbose=False); print("        hel1/2:",[d[3] for d in c['desc'] if d[0]=='1/2'])
