import pickle, sys
from fractions import Fraction as Fr
import numpy as np
fm = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x675/forms.pkl','rb'))
print(type(fm), list(fm.keys()) if isinstance(fm, dict) else len(fm))
f0 = fm['forms'][0]
print(len(fm['forms']), list(f0.keys()))
for k,v in f0.items():
    print(k, type(v), (v.shape if hasattr(v,'shape') else (list(v.keys()) if isinstance(v,dict) else v)))
