from lib4 import *
import time
t=time.time()
print("== D0 controls")
# standard x664 point reproduced with raw words: RS4 on each chirality, mass  psibar' g^{mn} psi type; here just hat/psi words.
S=Sys(0); rs14(S,1,PR,None); rs14(S,1,PL,None)
print(" massless 4D RS (both chiralities): generic rank deficiency (gauge) =",gauge_rank(S)," (expect 8 = 2 x 4)")
# RS in (hat, lambda) variables: identify (a,b,alpha)
a_,b_,al_=sp.symbols('a b al',real=True)
S1=Sys(0); rs14(S1,1,PR,None)
S2=Sys(0); S2.vv(a_,PR,PR,pslash); S2.add(b_,S2.tr(PR),eye(4),S2.div(PR)); S2.add_real(al_,S2.tr(PR),pslash,S2.tr(PR))
sol=sp.solve(list((S1.K-S2.K).applyfunc(sp.expand)),[a_,b_,al_],dict=True); print(" RS4 = hat words with (a,b,alpha) =",sol)
S1=Sys(0); S1.vv(-1,PR,PR,pslash,hat=False)
sol=sp.solve(list((S1.K-S2.K).applyfunc(sp.expand)),[a_,b_,al_],dict=True); print(" -raw psibar pslash psi = hat words with (a,b,alpha) =",sol)
print(" time",time.time()-t)
