"""Builds small synthetic PDF and DOCX files for tests (invented text, no real contract or party)."""

from __future__ import annotations

from io import BytesIO
from zipfile import ZIP_DEFLATED, ZipFile


def _pdf_string(text: str) -> bytes:
    return b"(" + text.replace("\\", "\\\\").replace("(", "\\(").replace(")", "\\)").encode("latin-1") + b")"


def pdf(*pages: list[str]) -> bytes:
    """A valid PDF with one text line per entry (Helvetica, Latin-1 text)."""
    page_ids = [4 + 2 * i for i in range(len(pages))]
    objects: list[bytes] = [
        b"<< /Type /Catalog /Pages 2 0 R >>",
        b"<< /Type /Pages /Kids [" + b" ".join(b"%d 0 R" % i for i in page_ids) + b"] /Count %d >>" % len(pages),
        b"<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
    ]
    for page_id, lines in zip(page_ids, pages):
        stream = b"BT /F1 11 Tf 14 TL 50 780 Td " + b"".join(_pdf_string(line) + b" Tj T* " for line in lines) + b"ET"
        objects.append(
            b"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents %d 0 R >>"
            % (page_id + 1)
        )
        objects.append(b"<< /Length %d >>\nstream\n" % len(stream) + stream + b"\nendstream")

    output = BytesIO()
    output.write(b"%PDF-1.4\n")
    offsets = []
    for number, body in enumerate(objects, start=1):
        offsets.append(output.tell())
        output.write(b"%d 0 obj\n" % number + body + b"\nendobj\n")
    xref = output.tell()
    output.write(b"xref\n0 %d\n0000000000 65535 f \n" % (len(objects) + 1))
    for offset in offsets:
        output.write(b"%010d 00000 n \n" % offset)
    output.write(b"trailer\n<< /Size %d /Root 1 0 R >>\nstartxref\n%d\n%%%%EOF\n" % (len(objects) + 1, xref))
    return output.getvalue()


def docx(*paragraphs: str | tuple[str, str]) -> bytes:
    """A DOCX; a (style, text) tuple gives the paragraph a style such as Heading1."""
    body = ""
    for paragraph in paragraphs:
        style, text = paragraph if isinstance(paragraph, tuple) else (None, paragraph)
        properties = f'<w:pPr><w:pStyle w:val="{style}"/></w:pPr>' if style else ""
        body += f"<w:p>{properties}<w:r><w:t>{text}</w:t></w:r></w:p>"
    document = BytesIO()
    with ZipFile(document, "w", ZIP_DEFLATED) as archive:
        archive.writestr("[Content_Types].xml", "<Types/>")
        archive.writestr(
            "word/document.xml",
            f'<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>{body}</w:body></w:document>',
        )
    return document.getvalue()


SERVICE_AGREEMENT_PAGES = [
    [
        "HIZMET SOZLESMESI",
        "1. Taraflar",
        "Bu sozlesme Ornek Yazilim A.S. ile Deneme Lojistik Ltd. Sti. arasinda",
        "imzalanmistir.",
        "2. Sure",
        "Sozlesme 01.01.2026 tarihinde baslar ve 31.12.2026 tarihinde sona erer.",
        "Taraflardan biri 15 gun once bildirimde bulunmadikca sozlesme bir yil uzar.",
    ],
    [
        "3. Odeme",
        "Hizmet bedeli fatura tarihinden itibaren 90 gun icinde odenir.",
        "4. Sorumluluk",
        "Yuklenici, hizmetten dogan zararlardan sinirsiz olarak sorumludur.",
    ],
]
