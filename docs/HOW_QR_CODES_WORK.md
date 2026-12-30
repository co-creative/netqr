# How a QR code works

A QR code is a text, written as a grid of dark and light squares instead of letters. One such square is called a **module**. This page follows one text, `https://co-creative.be`, until it is a finished code. You need no knowledge of codes to read it.

1. The text becomes a row of ones and zeros.
2. Extra data is added, so the code can still be read when a part is dirty or damaged.
3. The ones and zeros get their place in a grid, between patterns that help a phone to find that grid.
4. The result is made easier to read, and a note is added that says how.

The library drew every figure below, so they show what it really does.

## From text to ones and zeros

A computer stores everything as **bits**: ones and zeros. Eight bits together are a **byte**, and a byte is enough for one simple letter. The letter `h`, for example, is number 104 in the usual list of characters, which is `01101000` in bits. Accents and emoji take two to four bytes.

In a QR code, a dark module is a 1 and a light module is a 0. Our text has 22 characters, so 22 bytes. A reader also has to know what it is reading and where that stops, so the code holds a little more:

| Bits | Meaning |
|---|---|
| `0100` | What follows is text in bytes |
| `00010110` | There are 22 of them |
| `01101000 01110100 01110100 ...` | The text: `h`, `t`, `t`, ... |
| `0000` | The end |

Together that is 24 bytes.

Some texts can be written shorter. When there are only digits, three of them fit in 10 bits. When there are only capitals, digits and a few signs, two characters fit in 11 bits. The library uses the shortest way that works for the whole text.

## Repairing damage

Codes get dirty, scratched and folded, so a reader will get some bytes wrong. That is why a QR code holds extra bytes, calculated from the text, that make it possible to find the mistakes and undo them. This is called **error correction**.

Suppose you want to send someone two numbers. Draw them as two points, put a straight line through them, and send four points of that line instead of two. If one of the four arrives wrong, the other three are still on one line, and the wrong one isn't. The receiver sees which point is wrong, and also where it should have been. QR codes do the same with bytes, and with a more complex curve than a line. The method is called Reed-Solomon, and CDs use it too.

Two extra bytes repair one wrong byte. You choose how many extra bytes there are, with one of four **levels**:

| Level | `QrErrorCorrection` | Can be repaired |
|---|---|---|
| L | `Low` | about 7% of the bytes |
| M | `Medium`, the default | about 15% |
| Q | `Quartile` | about 25% |
| H | `High` | about 30% |

The price is space: the same text needs a larger code at a higher level.

## The size, and how much fits

A QR code comes in 40 sizes, called **versions**. The word has nothing to do with old and new. Version 1 is a grid of 21 by 21 modules, and each next version has 4 more on each side, up to 177 by 177 for version 40.

How much text fits depends on the version, the level and the kind of text:

| Version | Modules | Level | Only digits | Capitals and digits | Any text, in bytes |
|---|---|---|---|---|---|
| 1 | 21 x 21 | M | 34 | 20 | 14 |
| 2 | 25 x 25 | M | 63 | 38 | 26 |
| 5 | 37 x 37 | M | 202 | 122 | 84 |
| 10 | 57 x 57 | M | 513 | 311 | 213 |
| 20 | 97 x 97 | M | 1600 | 970 | 666 |
| 40 | 177 x 177 | M | 5596 | 3391 | 2331 |
| 40 | 177 x 177 | L | 7089 | 4296 | 2953 |
| 40 | 177 x 177 | H | 3057 | 1852 | 1273 |

So the most that a QR code can hold is 2,953 bytes, or 7,089 digits. That is about a page of text, and far too little for a photo. That is why most codes hold only a web address: the phone gets the rest from the internet.

In practice, stay far below the maximum. More modules on the same piece of paper are smaller modules, and a phone has to see each of them. A web address needs version 2 to 5, and a payment about version 5.

Our text is 22 bytes. At level M that doesn't fit in version 1, which holds 14, but it does fit in version 2, which holds 26:

```csharp
using Net.Code.Qr;

var code = QrCode.Encode("https://co-creative.be");
Console.WriteLine(code.Version); // 2
Console.WriteLine(code.Size); // 25
```

At level M, version 2 has room for 28 bytes and 16 extra bytes for the correction. Our text with its beginning and end was 24 bytes, so 4 bytes of filling without a meaning follow. With 16 extra bytes, a reader can repair any 8 wrong bytes, wherever they are.

## Finding the grid

A phone doesn't get a neat grid. It gets a photo: turned, at an angle, with other things around the code. So a part of the modules holds no text. They are always the same, and help to find the grid.

![The code with three kinds of patterns in colour: large squares in three corners, two dotted lines between them, and a small square near the fourth corner](images/qr-patterns.svg)

**Finder patterns** answer the question "is there a code here, and which way is up?" They are the large squares in three corners. A line through the middle of one always crosses dark, light, dark, light and dark, with the middle part three times as wide as the others. That is true in every direction, also when the code is turned, and it is rare elsewhere in a photo. The corner without a large square tells how the code is turned.

**Timing patterns** answer the question "where is each row and column?" They are the two dotted lines between the finder patterns, and they work as a ruler:

![The rows around the horizontal timing pattern, with the columns numbered from 1 to 25: the pattern is dark in every odd column and light in every even one](images/qr-timing.svg)

- **The problem:** a reader can measure in the photo how wide a module is, but never exactly. If it is wrong by 4%, it is half a module off after 12 columns, and from there on it reads the wrong squares. In the text itself it can't notice that, because three dark modules next to each other look like one wide bar.
- **The solution:** in the timing pattern, dark and light always take turns. Every change is exactly one module further. By counting the changes, a reader knows how many columns there are and where each one is. The vertical line does the same for the rows.

The name comes from electronics, where a regular signal that says when to read the next bit is called a timing signal. Not every reader needs these lines: some calculate the grid from the squares alone.

**The alignment pattern** answers the question "is the grid straight?" It is the small square near the fourth corner. When the paper is bent or the phone is held at an angle, this square isn't quite where the reader expects it, and that tells how to correct the rest of the grid. Version 1 is too small to need one, and large codes have up to 46.

Around the whole code there has to be a white border of 4 modules, the **quiet zone**. Without it, a dark background or a text would run into the finder patterns.

## Placing the bytes

The other modules are for the 44 bytes: 28 for the text with its filling, and 16 for the correction. They follow a fixed path, bit by bit. Press **Play** to see it, or place one byte at a time. A 1 becomes a dark module and a 0 a light one:

<iframe src="images/qr-placing.html" title="Animation: the bits of the code go to their place in the grid" loading="lazy" style="display:block;width:100%;height:min(620px,100vw + 160px);margin-bottom:1.2rem;border:0;border-radius:10px"></iframe>

The bytes here are the whole row of bits, cut into pieces of eight. The first is `01000001`: the four bits that say "text in bytes", and the first four of the length. The finished code looks different from this one, because the next step changes some modules again.

This is the same path with the number of each byte:

![The grid with the bytes numbered from 1 to 44: byte 1 is at the bottom right, and the path goes up and down in strips of two modules towards the left](images/qr-path.svg)

The path starts at the bottom right and goes up in a strip of two modules wide. At the top it turns, comes down in the next strip, and so on to the left. It skips the grey modules: the patterns from above, a few places that a later step uses, and 7 modules that are left over. Most bytes are a block of 2 by 4 modules, and some are bent around a pattern.

Larger codes divide their bytes into **blocks**, each with its own correction. Along the path, the blocks take turns: a byte of the first, a byte of the second, and so on. A stain then damages every block a little, instead of one block beyond repair.

## The mask

There is one problem left. Some texts give large areas that are all dark or all light, where a reader loses count of the modules. Others happen to give something that looks like a finder pattern.

The solution is to change some of the modules in a way that the reader can undo. A **mask** is a fixed pattern that says which modules change colour, from dark to light and from light to dark. The standard has eight, numbered 0 to 7. In this figure, the purple modules change colour. The grey ones never do: they aren't part of the text.

![The eight masks, with the penalty points that each gives for this text: mask 2 has the fewest](images/qr-masks.svg)

Mask 0 is a chessboard, mask 1 changes every second row, and **mask 2** changes every third column, starting with the first. The number is only a name: a higher one isn't better.

Which one is best depends on the text, so the library tries all eight. It gives each result penalty points for what makes a code hard to read:

- five or more modules of the same colour in a row;
- squares of 2 by 2 modules in one colour;
- something that looks like a finder pattern;
- many more dark modules than light ones, or the other way around.

The mask with the fewest points wins. For our text that is mask 2, with 385 points. This is what it does:

![Three grids: the code before the mask, the columns that mask 2 changes, and the code after it](images/qr-mask.svg)

To undo it, a reader changes the same modules again, and has the original back.

## The note for the reader

A reader has to know two things before it can start: the level of the error correction, and the number of the mask. That is the **format information**, in the strips next to the finder patterns:

![The code with the format information in colour: strips of one module wide next to the three large squares](images/qr-format.svg)

The level takes two bits and the mask three: `00` for level M and `010` for mask 2. Ten more bits repair damage in these five. In the figure you see other bits, because the standard always flips the same ones of these 15, so the strip is never completely light. Because nothing can be read without this note, it is in the code twice: once at the top left, and once divided over the other two corners. From version 7 on, the code holds its version number too, also twice.

That completes the code.

## How a phone reads it

Reading is the same in the opposite order:

1. **Find the code:** look for the three finder patterns. They give the place, the direction and roughly the size.
2. **Find the grid:** use the timing and alignment patterns to know where the middle of each module is.
3. **See the bits:** dark is 1 and light is 0.
4. **Read the format information:** it gives the level and the mask.
5. **Undo the mask.**
6. **Follow the path** and collect the bytes.
7. **Repair** the wrong bytes.
8. **Read the text:** how it is written, how long it is, and then the characters.

## Why a logo can cover a part

![On the left a code with the co-creative logo in the middle, on the right the same code with the damaged bytes marked](images/qr-logo.svg)

QR codes have no special place for a [logo](QR_CODES.md#a-logo). It simply covers a part of the code, and to a reader that is damage like any other. The error correction repairs it.

So the question isn't how much of the picture is covered, but how many bytes are hit. One covered module is enough to lose its whole byte. On the right, the red square is what the logo and its border cover, and the pink modules are the rest of the bytes that are lost with it.

This code has the same text at level H, in version 6 to make more room. It has 172 bytes in 4 blocks, and a reader can repair 14 wrong bytes in each block. The logo hits 28 bytes, and at most 7 in one block. That is half of what can be repaired. The library never lets a logo use more, so the other half stays for real damage.
