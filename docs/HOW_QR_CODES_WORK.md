# How a QR code works

A QR code is a grid of dark and light squares, called modules. Some have a fixed place and help a phone to find the code. The others are the bits of your text, with extra bytes that repair damage.

The figures on this page come from the library itself. The example is this code: version 2, with 25 by 25 modules.

```csharp
using Net.Code.Qr;

var code = QrCode.Encode("https://co-creative.be");
Console.WriteLine($"version {code.Version}, {code.Size} modules"); // version 2, 25 modules
```

## The parts

![A QR code with each part in its own colour: three large squares in the corners, two dotted lines between them, a small square at the bottom right, and strips next to the corners](images/qr-parts.svg)

- **Finder patterns** are the three large squares. Any straight line through the middle crosses dark and light in the proportions 1:1:3:1:1, at every angle, so a phone finds them quickly. The corner without one shows which way is up.
- **Timing patterns** are the two dotted lines. They alternate dark and light, so a reader can count the modules.
- **The alignment pattern** is the small square. It corrects for a page that is bent or seen at an angle. Larger codes have more of them, and version 1 has none.
- **The format** says which error correction and which mask the code has. It is there twice, because nothing can be read without it.
- **The content** and its correction fill the rest. The white border, the quiet zone, belongs to the code too: it separates the code from what is around it.

There are 40 versions, which are sizes. Version 1 has 21 by 21 modules and each next one has 4 more on a side, up to 177 by 177. From version 7 on, the code also holds its version number, twice.

## From text to bits

The address has 22 characters. In the code they become:

| Bits | Meaning |
|---|---|
| `0100` | The mode: bytes follow |
| `00010110` | The length: 22 |
| `01101000 01110100 01110100 ...` | The text in UTF-8, 8 bits for a character: `h`, `t`, `t`, ... |
| `0000` | The end |

That makes 24 bytes. This code has room for 28, so four bytes of filling follow, always `11101100` and `00010001` in turn.

Text of only digits takes a shorter mode, with three digits in 10 bits. Capitals with digits and a few signs also have one, with two characters in 11 bits. The library takes the shortest mode that fits the whole text.

## Error correction

A code gets dirty, folded or covered. That is why it holds more than the text: the Reed-Solomon method, which CDs use too, adds 16 correction bytes to the 28 bytes of this code.

The idea is that of points on a line. Two points fix a line. Write down four points of it, and somebody who gets one wrong point sees that it isn't on the line of the other three, and can put it back. Reed-Solomon does the same with bytes and a more complex curve.

Two correction bytes repair one wrong byte: one to find it and one to know its value. So this code survives any 8 wrong bytes, wherever they are. The four [levels](QR_CODES.md#error-correction) differ only in how many correction bytes there are.

A larger code is divided into blocks, each with its own correction. The bytes of the blocks take turns, so one stain is spread over all of them.

## The order of the bytes

![The same code, with its bytes numbered: byte 1 is at the bottom right, and the path goes up and down in strips of two modules towards the left](images/qr-path.svg)

The bytes start at the bottom right, in a strip of two modules wide. The path goes up, turns, comes down in the next strip, and so on to the left, around the fixed patterns. Each byte is a block of 8 modules, bent where it has to be.

## The mask

![Three grids: the code before masking, the pattern of the mask, and the code after it](images/qr-mask.svg)

Bits can form large plain areas, or something that looks like a finder pattern. Both confuse a reader. A mask prevents that: a regular pattern that swaps dark and light where it applies. There are eight. The library tries them all, gives each result penalty points for such areas, and keeps the best: mask 2 here. The reader sees in the format which one it is, and swaps the modules back.

## How a phone reads it

1. It finds the three finder patterns, and from them the place, the angle and the size of the grid.
2. It looks at the middle of every module: dark is 1 and light is 0.
3. It reads the format, and takes the mask away.
4. It follows the path and collects the bytes of each block.
5. It repairs the wrong bytes with the correction bytes.
6. It reads the mode, the length and the text.

## Why a logo can cover a part

![On the left a code with the co-creative logo in the middle, on the right the same code with the modules of the damaged bytes marked](images/qr-logo.svg)

A [logo](QR_CODES.md#a-logo) isn't a feature of the standard. It is damage, which the reader repairs like a stain. What counts is therefore not how much of the picture is covered, but how many bytes are hit: one covered module is enough to lose a byte.

The code above is large for its text, to make room: version 6 at level H has 172 bytes in 4 blocks, and the reader can repair 14 wrong bytes in each block. The logo with its border touches 28 bytes, and at most 7 in one block. That is half of what can be repaired. The library never uses more, so the other half stays for real damage.
