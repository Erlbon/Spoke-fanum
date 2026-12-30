# Third-party notices

Spoke-Fanum is licensed under the Apache License 2.0 (see `LICENSE`). It adapts code from the projects below. Each
entry keeps the notice of its licence and names where the code is in Spoke-Fanum. The code came to Spoke-Fanum from
Roda (`src/Roda.ScreenGrab`) on 11 Dec 2026.

## Captura (MIT)

Source: https://github.com/MathewSachin/Captura, `src/Captura/Windows/RegionPickerWindow.xaml.cs`.
In Spoke-Fanum: `src/Fanum.Engine/RegionPickerWindow.cs` (the screen grabber's crop picker, written in Roda on 4 Dec 2026).

```
MIT License

Copyright (c) 2020 Mathew Sachin

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Sdcb.SimdCodecs.Png & Sdcb.SimdCodecs.Webp (MIT)

Source: https://github.com/sdcb/SimdCodecs (NuGet packages `Sdcb.SimdCodecs.Png` and `Sdcb.SimdCodecs.Webp`).
In Spoke-Fanum: `src/Fanum.Engine/PngCodec.cs` (compressed PNG encoding for clipboard grabs and PNG saves) and
`src/Fanum.Engine/WebpCodec.cs` (WebP encoding for Save As).

```
MIT License

Copyright (c) 2026 sdcb

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## SimdPaddleOCR and the PP-OCRv6 model (Apache License 2.0)

Source: https://github.com/sdcb/SimdPaddleOCR (NuGet packages `Sdcb.SimdPaddleOCR` and
`Sdcb.SimdPaddleOCR.Models.ChineseV6Small`, with `Sdcb.SimdPaddleOCR.ModelProvider` and
`Sdcb.SimdPaddleOCR.Models.TextLineOrientation`). Copyright (c) 2026 Sdcb.PaddleOCR contributors.
In Spoke-Fanum: `src/Fanum.Engine/GrabText.cs` reads the text in a grab with it.

The packages hold models from PaddleOCR, https://github.com/PaddlePaddle/PaddleOCR: PP-OCRv6 small (finding and reading
text) and PP-LCNet text line orientation. Copyright (c) 2016 PaddlePaddle Authors. All Rights Reserved.

Both are licensed under the Apache License 2.0; its text is in `LICENSE`.

## Microsoft PowerToys (MIT)

Source: https://github.com/microsoft/PowerToys, `src/modules/PowerOCR/PowerOCR/Services/ScreenCaptureService.cs`
(Text Extractor). In Spoke-Fanum: `src/Fanum.Engine/ScreenSnapshot.cs` (the screen capture, written in Roda on 4 Dec 2026).
Also `src/modules/PowerOCR/PowerOCR/Helpers/OcrExtensions.cs` and `ImageMethods.cs` (Text Extractor's reading with
Windows.Media.Ocr: enlarging small grabs, joining Chinese and Japanese words without spaces). In Spoke-Fanum:
`src/Fanum.Engine/GrabText.cs` and the text extractor's rules in `GrabLogic.cs` (written in Roda on 9 Dec 2026).

```
The MIT License

Copyright (c) Microsoft Corporation. All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.
```

## Jost, Atkinson Hyperlegible Next, Atkinson Hyperlegible Mono (SIL Open Font License 1.1)

Roda's typefaces, in `Roda-Look/Fonts` (the submodule Roda-Look) and built into the program. Their licences' full texts are the
`*-OFL.txt` files there and in the `Fonts` folder beside the program. The fonts are not changed and are not sold on their own.

- Jost: https://github.com/indestructible-type/Jost, version 3.710 (Light, Regular, Medium, SemiBold, Bold, Italic). Copyright 2020
  The Jost Project Authors.
- Atkinson Hyperlegible Next: https://github.com/googlefonts/atkinson-hyperlegible-next, version 2.001 (Regular, Medium, SemiBold,
  Bold, Italic), made by the Braille Institute of America. Copyright 2020-2024 The Atkinson Hyperlegible Next Project Authors.
- Atkinson Hyperlegible Mono: https://github.com/googlefonts/atkinson-hyperlegible-next-mono (Regular, Bold, Italic, Bold Italic),
  made by the Braille Institute of America. Copyright 2020-2024 The Atkinson Hyperlegible Mono Project Authors.
