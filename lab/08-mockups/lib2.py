import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib import *
import lib as _lib
# The one-harness frame: the scope bar shows only attached harnesses, each with a budget gauge and, where the
# harness has them, its limit resets as hearts. Sessions are the unit on the canvas and time runs left to right.
LONG={'CP':'GitHub Copilot','CC':'Claude Code','CX':'Codex'}
def heart(cx,cy,s,fill='none',stroke=LS,sw=1.25,op=1,strike=False):
    d=(f'M {cx:.2f} {cy+s*0.95:.2f} C {cx-s*0.35:.2f} {cy+s*0.55:.2f}, {cx-s:.2f} {cy+s*0.15:.2f}, {cx-s:.2f} {cy-s*0.3:.2f} '
       f'C {cx-s:.2f} {cy-s*0.95:.2f}, {cx-s*0.15:.2f} {cy-s*0.95:.2f}, {cx:.2f} {cy-s*0.35:.2f} '
       f'C {cx+s*0.15:.2f} {cy-s*0.95:.2f}, {cx+s:.2f} {cy-s*0.95:.2f}, {cx+s:.2f} {cy-s*0.3:.2f} '
       f'C {cx+s:.2f} {cy+s*0.15:.2f}, {cx+s*0.35:.2f} {cy+s*0.55:.2f}, {cx:.2f} {cy+s*0.95:.2f} Z')
    path(d,stroke,sw,op=op,fill=fill)
    if strike: line(cx-s*1.15,cy+s*1.0,cx+s*1.15,cy-s*1.0,stroke,sw+0.25,op=op)
def hearts(x,y,n,hue,slots=4,s=5.5,num=True,size=12.5):
    # the number, then up to `slots` hearts: filled for a reset you hold, hollow for an empty slot, one struck heart at zero
    if num: tx(x,y+4.5,str(n),size,T if n>0 else T3,600); x+=tw(str(n),size,600)+7
    if n==0: heart(x+s,y,s,'none',T3,1.25,strike=True); return x+2*s+4
    for i in range(slots):
        if i<n: heart(x+s,y,s,hue,hue,1)
        else: heart(x+s,y,s,'none',LS,1.25)
        x+=2*s+4
    return x
def budget(x,y,w,before,sess,hue,state='ok',h=6,tick=True):
    # used before this session (dim), used by this session (the harness colour), left (the track)
    if before is None: rect(x,y,w,h,'none',LS,1,h/2,'3 3'); return
    rect(x,y,w,h,LN,rx=h/2); b=w*before/100; s=w*sess/100
    if b>0: rect(x,y,max(h,b),h,T3,rx=h/2)
    if s>0: rect(x+b-(h/2 if b>0 else 0),y,max(h,s+(h/2 if b>0 else 0)),h,hue,rx=h/2)
    if tick: line(x+w*0.8,y-2.5,x+w*0.8,y+h+2.5,WARN if state!='ok' else LS,1)
def chip(x,c,long):
    m=c['m']; name=LONG[m] if long else NAME[m]; disc(x+9,20,m); tx(x+24,24.5,name,12.5,T); gx=x+24+tw(name,12.5)+12
    sg(gx,20,c.get('st','rest'),HUE[m]); gx+=16; gw=84 if long else 52
    if c.get('bare'): return gx+16
    budget(gx,17,gw,c.get('before'),c.get('sess',0),HUE[m],c.get('state','ok')); gx+=gw+9
    tx(gx,24.5,c['label'],11.5,WARN if c.get('state')=='low' else T2); gx+=tw(c['label'],11.5)
    if c.get('hearts') is not None: gx=hearts(gx+12,20,c['hearts'],HUE[m],slots=(4 if long else 3),s=5)
    return gx+24
def frame2(crumbs,view=1,tab=0,chips=(),lane=None,mode='live',clock='10:46:20',t=46.3,win=(0,75),strip=(),comp=None,dots=(),h=900,wait=None):
    sy1=h-48-(40 if lane else 0)
    rect(1080,40,360,h-40,P); line(1080,40,1080,h,LN); x=1100
    for i,tt in enumerate(('Inspector','Conversation','Memory')):
        w_=tw(tt,13,600 if i==tab else 400); tx(x,65,tt,13,T if i==tab else T2,600 if i==tab else 400)
        if i==tab: rect(x,77,w_,2,T)
        x+=w_+26
    line(1080,80,1440,80,LN)
    cy0=composer(comp,h) if comp else h
    rect(48,sy1,1032,48,P); line(48,sy1,1080,sy1,LN); ty=sy1+24; X=lambda m_: 190+790*(m_-win[0])/(win[1]-win[0]); hx=X(t)
    if mode=='live': rect(70,ty-7,3.5,14,T2); rect(78,ty-7,3.5,14,T2)
    else: poly(f'70,{ty-7} 82,{ty} 70,{ty+7}',T2,T2,1)
    mono(98,ty+4.5,clock,12.5,T); line(190,ty,980,ty,LN,2); first=chips[0]['m'] if chips else 'CP'
    for (a_,b_,m) in strip:
        dy=-6 if m==first else 3; c=HUE[m]; xa=X(a_); xb=X(b_)
        if xa<hx: rect(xa,ty+dy,min(xb,hx)-xa,3,c,rx=1.5)
        if xb>hx: rect(max(xa,hx),ty+dy,xb-max(xa,hx),3,c,rx=1.5,op=0.25)
    if wait is not None: rect(X(wait),ty-13,hx-X(wait),3,WARN,rx=1.5,op=0.9); diamond(X(wait),ty-19,4,stroke=WARN,sw=1.25,fill=WARN,fo=0.28)
    circ(hx,ty,6.5,T)
    if mode=='live': rect(1000,ty-13,62,26,'none',T,1.5,13); circ(1016,ty,3.5,T); tx(1027,ty+4.5,'Live',12.5,T,600)
    else: rect(960,ty-13,104,26,'none',LS,1,13); tx(1012,ty+4.5,'Return to live',12,T,500,'middle')
    if lane:
        ly=h-40; rect(48,ly,1032,40,P); line(48,ly,1080,ly,LN); cap(72,ly+25,f'Waiting on you  ·  {len(lane)}'); x=210
        for (m,text,timer,buttons) in lane:
            cw=tw(text,12.5)+62+tw(timer,11.5)+20; rect(x,ly+6,cw,28,R,LS,1,6); sg(x+18,ly+20,'wait')
            if m=='over': _lib.ohex(x+42,ly+20,8)
            else: disc(x+42,ly+20,m)
            tx(x+60,ly+24.5,text,12.5,T); tx(x+cw-12,ly+24.5,timer,11.5,T3,400,'end'); x+=cw+12
            for (lb,kd) in buttons: x=btn(x,ly+6,lb,kd,28)
    rect(0,40,48,h-40,P); line(48,40,48,h,LN)
    for i in range(4):
        cy=64+48*i; sel=(i==view); c=T if sel else T3
        if sel: rect(6,cy-17,36,34,R,'none',0,6); rect(0,cy-14,2.5,28,T)
        if i==0:
            for (dx,dy) in [(0,0),(8,0),(0,8),(8,8)]: rect(17+dx,cy-7+dy,5.5,5.5,'none',c,1.25,1)
        elif i==1: poly(hexpts(24,cy,8.5),'none',c,1.5); circ(24,cy,2,c)
        elif i==2: line(15,cy-6,31,cy-6,c,1.5); line(15,cy,26,cy,c,1.5); line(15,cy+6,33,cy+6,c,1.5)
        else: diamond(24,cy,7.5,stroke=c,sw=1.5,fill='none')
        if i in dots: circ(38,cy-13,3.5,WARN)
    rect(0,0,W,40,P); line(0,40,W,40,LN); tx(16,26,'‹',17,T3); tx(36,26,'›',17,T3); x=68
    for i,cname in enumerate(crumbs):
        last=(i==len(crumbs)-1); tx(x,25,cname,13,T if last else T2,600 if last else 400); x+=tw(cname,13,600 if last else 400)+8
        if not last: tx(x,25,'›',13,T3); x+=14
    x=max(x+24,470 if len(chips)==1 else 420)
    for c in chips: x=chip(x,c,len(chips)==1)
    if len(chips)==1 or all(c.get('bare') for c in chips):
        if mode=='live': circ(x+8,20,3.5,T); tx(x+18,24.5,'Live',12.5,T,600)
        else: circ(x+8,20,3.5,'none',T2,1.25); tx(x+18,24.5,'Replay  '+clock,12.5,T,600)
    rect(1040,7,268,26,R,LN,1,6); tx(1052,24.5,'Search, or ask the mind',12.5,T3); mono(1298,24.5,'Ctrl K',11,T3,'end')
    line(1352,20,1362,20,T3,1.25); rect(1384,15,10,10,'none',T3,1.25); line(1416,15,1426,25,T3,1.25); line(1426,15,1416,25,T3,1.25)
    return cy0
# ---- parts of the session canvas
def arrow(x1,y1,x2,y2,stroke=T3,sw=1.25,dash='',op=1,hs=5.5):
    line(x1,y1,x2,y2,stroke,sw,dash,op); ang=math.atan2(y2-y1,x2-x1)
    for da in (2.62,-2.62): line(x2,y2,x2+hs*math.cos(ang+da),y2+hs*math.sin(ang+da),stroke,sw,op=op)
def plabel(x,y,text,fill=T3,anchor='middle',bg=G):
    w_=tw(text,10,400,'m')+10; x0=x-w_/2 if anchor=='middle' else (x-5 if anchor=='start' else x-w_+5)
    rect(x0,y-10,w_,14,bg,'none',0,3,fo=0.92); mono(x,y,text,10,fill,anchor)
def tag(x,y,text,color=T3,anchor='middle',fill=G):
    w_=tw(text,10.5,500)+14; x0=x-w_/2 if anchor=='middle' else x
    rect(x0,y-11,w_,17,fill,color,1,8.5); tx(x0+w_/2,y+1.5,text,10.5,color,500,'middle'); return x0+w_
def rev(x,y,kind,label,more='',sub='',sel=False,op=1,lx=None,subw=None):
    # a revision of a decision. kind: you (said by you), assumed (an agent's assumption), proposed (waits on you), old (replaced)
    s=14
    if sel: diamond(x,y,s+8,stroke=T,sw=2,fill='none')
    if kind=='you': diamond(x,y,s,stroke=T,sw=2,fill=G,op=op); circ(x,y,3,T,op=op)
    elif kind=='proposed': diamond(x,y,s,stroke=WARN,sw=1.75,fill=G,op=op,dash='4 3')
    elif kind=='old': diamond(x,y,s,stroke=T3,sw=1.5,fill=G,op=op,dash='4 3')
    else: diamond(x,y,s,stroke=T2,sw=1.5,fill=G,op=op,dash='4 3')
    lx=lx if lx is not None else x+s+(14 if sel else 10)
    tx(lx,y-3,label,12.5,T if kind!='old' else T2,600,op=op,deco='line-through' if kind=='old' else '')
    if more: tx(lx+tw(label,12.5,600)+8,y-3,more,11.5,WARN if kind=='proposed' else T2,op=op)
    if sub:
        yy=y+14
        for ln in (wrap(sub,subw,11.5) if subw else [sub]): tx(lx,yy,ln,11.5,T3 if kind!='you' else T2,op=op); yy+=16
def sess(x,y,label,role,time,m='CP',st=None,op=1,r=24,note=''):
    # a session: full size while it is live, small and hollow once it has ended
    if st: agent(x,y,m,st,'',r=r,name=False,op=op); ly=y+r+15+24
    else: poly(hexpts(x,y,13),G,HUE[m],1.75,op*0.85); tx(x,y+3.5,m,8,T2,700,'middle',op=op); ly=y+13+24
    tx(x,ly,label,13,T,600,'middle',op=op); tx(x,ly+17,role,11.5,T2,400,'middle',op=op); mono(x,ly+33,time,10.5,T3,'middle',op=op)
    if note: tx(x,ly+50,note,11,T3,400,'middle',op=op)
    return ly+33
def filen(x,y,name,op=1,stroke=T2,sel=False):
    if sel: circ(x,y,13,'none',T,2)
    circ(x,y,8,G,stroke,1.5,op=op); mono(x+17,y+4,name,10.5,T2,op=op)
def chk(x,y,ok,label='',sub='',op=1,sel=False,run=False):
    c=T2 if run else (GOOD if ok else CRIT)
    if sel: rect(x-14,y-14,28,28,'none',T,2,7)
    rect(x-8,y-8,16,16,G,c,1.75,3,op=op,dash='3 2.5' if run else '')
    if run: circ(x,y,1.8,c,op=op)
    elif ok: path(f'M {x-4.2} {y+0.2} L {x-1.2} {y+3.4} L {x+4.4} {y-3.4}',c,1.75,op=op)
    else: line(x-3.4,y-3.4,x+3.4,y+3.4,c,1.75,op=op); line(x+3.4,y-3.4,x-3.4,y+3.4,c,1.75,op=op)
    lx=x+(23 if sel else 17)
    if label: tx(lx,y+(-2 if sub else 4.5),label,11.5,T if sel else T2,400,op=op)
    if sub: mono(lx,y+13,sub,10,T3,op=op)
def you(x,y,op=1,r=8.5): circ(x,y,r,G,T,1.75,op=op); circ(x,y,2.6,T,op=op)
def bx(d): return d
CP1=[{'m':'CP','st':'work','before':58,'sess':4,'label':'62%  ·  resets 1 Dec'}]
STRIP=[(2,12,'CP'),(14,22,'CP'),(36,48,'CP'),(49,60,'CP')]
