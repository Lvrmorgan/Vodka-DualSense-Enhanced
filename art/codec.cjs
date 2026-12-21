(function(){
const fs=require('fs'),z=require('zlib'),sharp=require('sharp'),base=__dirname+'/',W=2048,H=1024;
function blocks(fn){
for(let i=0;i<W*H/16;i++){
let x=(i>>12)%8*64,y=(i>>15)*64,a=1,b=1;
for(let k=0;k<12;k++){let v=i>>k&1;if('xyxyyxyxyxyx'[k]=='x'){x+=v*a;a*=2}else{y+=v*b;b*=2}}
fn(i*16,(x+y*W)*16)
}}
const weights=[0,4,9,13,17,21,26,30,34,38,43,47,51,55,60,64]
function decode(data){
let pixels=Buffer.alloc(W*H*4),l=W,t=H,r=0,b=0;
blocks((off,start)=>{
let pos=0;function read(n){let j=off+(pos>>3),s=pos%8;pos+=n;return ((data[j]|data[j+1]<<8)>>s)&((1<<n)-1)}
if(read(7)!=64)throw Error('mode '+data[off]+' '+off)
let e=Array.from({length:8},()=>read(7)*2),p=[read(1),read(1)]
for(let k=0;k<16;k++){
let j=start+4*((k>>2)*W+k%4),w=weights[read(k?4:3)]
for(let c=0;c<4;c++)pixels[j+c]=((64-w)*(e[2*c]+p[0])+w*(e[2*c+1]+p[1])+32)>>6
if(pixels[j+3]>180){let x=(j/4)%W,y=Math.floor(j/4/W);l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y)}
}
})
console.log({l,t,r,b,ratio:(r-l+1)/(b-t+1)})
return sharp(pixels,{raw:{width:W,height:H,channels:4}})
}
module.exports={blocks,decode,W,H,base}
})()
