S=/tmp/r; N=${1:-20}; R=${2:-700}
python3 render.py $S/a.png ${R}x$R $N stand ok .95,1.35,.62,62 >$S/a.log 2>&1 & python3 render.py $S/b.png ${R}x$R $N happy happy -.95,1.25,.8,62 >$S/b.log 2>&1 &
python3 render.py $S/c.png ${R}x$R $N starving starving 1.45,.35,.6,60 >$S/c.log 2>&1 & python3 render.py $S/d.png ${R}x$R $N stand ok -.75,-1.2,1.05,62 >$S/d.log 2>&1 & wait
python3 -c "
from PIL import Image
R=$R
o=Image.new('RGB',(2*R,2*R))
for i,c in enumerate('abcd'): o.paste(Image.open(f'/tmp/r/{c}.png'),((i%2)*R,(i//2)*R))
o.save('/tmp/r/sheet.png')"
