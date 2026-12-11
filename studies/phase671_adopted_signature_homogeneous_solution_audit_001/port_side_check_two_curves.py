"""Phase671 side check, FLOAT ONLY, run once outside the program on 2026-12-11 (not run by the phase; scratch paths).
Independent of the C# tables: uses the exploration's own corrected reduced 55-variable system (wsys.py, Wsys_1_2.pkl) and numpy.
Result of the run: X at 9: norm 0.48360, det sign +1; X at 8.5: 0.54231, +1; Y at 8: 0.63849, -1; Y at 8.5: 0.62459, -1 (all steps converged);
max |X-Y| at 8.5: 0.0591; Y at 9: 0.64082, -1; X followed downward in steps of 0.0002 with det > 0 down to 8.0252, where Newton fails."""
import sys, pickle, numpy as np
sys.path.insert(0,'/tmp/claude-1000/s/072839315055/scratchpad/x672')
import wsys
S=wsys.WS('1_2'); m=S.m
segs=pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x672/segments_1_2.pkl','rb'))
P=[p for lo,hi,p in segs if hi>400 and np.linalg.norm(p[-1][1])<0.05][0]
def newton(T,k):
    for _ in range(40):
        r=S.F(T,k)
        if np.abs(r).max()<1e-14: return T,True
        T=T-np.linalg.solve(S.J(T,k),r)
    return T,False
def near(k): return min(P,key=lambda q:abs(q[0]-k))
def walk(T,k0,k1,n):
    out=[]
    for k in np.linspace(k0,k1,n+1):
        T,ok=newton(T,k); out.append((k,np.linalg.norm(T),np.sign(np.linalg.det(S.J(T,k))),ok))
    return T,out
k,T=near(9.0); Tx,ok=newton(T.copy(),9.0); print('X at 9: norm %.5f det sign %d'%(np.linalg.norm(Tx),np.sign(np.linalg.det(S.J(Tx,9.0)))))
Tx85,o=walk(Tx,9.0,8.5,500); print('X at 8.5: norm %.5f sign %d'%(o[-1][1],o[-1][2]))
k,T=near(8.0); print('exploration path point nearest 8:',k,np.linalg.norm(T)); Ty,ok=newton(T.copy(),8.0); print('Y at 8: norm %.5f sign %d'%(np.linalg.norm(Ty),np.sign(np.linalg.det(S.J(Ty,8.0)))))
Ty85,o=walk(Ty,8.0,8.5,500); print('Y at 8.5: norm %.5f sign %d all converged %s'%(o[-1][1],o[-1][2],all(x[3] for x in o)))
print('max |X-Y| at 8.5: %.4f ; residuals %.1e %.1e'%(np.abs(Tx85-Ty85).max(), np.abs(S.F(Tx85,8.5)).max(), np.abs(S.F(Ty85,8.5)).max()))
Ty9,o=walk(Ty85,8.5,9.0,500); print('Y at 9: norm %.5f sign %d'%(o[-1][1],o[-1][2]))
# X downward from 8.5 in tiny steps: where does Newton stop / sign change
T=Tx85.copy(); last=None
for k in np.arange(8.5,8.0,-0.0002):
    Tn,ok=newton(T.copy(),k); sg=np.sign(np.linalg.det(S.J(Tn,k)))
    if not ok or sg<0 or np.abs(Tn-T).max()>5e-3: print('X downward: event at kappa %.4f ok=%s sign=%d jump=%.2e norm %.5f'%(k,ok,sg,np.abs(Tn-T).max(),np.linalg.norm(Tn))); break
    T=Tn; last=k
print('X followed with det>0 down to %.4f norm %.5f'%(last,np.linalg.norm(T)))
