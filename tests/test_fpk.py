"""Tests for recursos/fpk.py, with archives built by the test itself."""
import os
import struct
import sys
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'recursos'))

import fpk


class Prs(unittest.TestCase):
    def test_literal_bytes(self):
        # one control byte (three 1 bits), then the three bytes
        self.assertEqual(fpk.prs(b'\xe0abc', 3), b'abc')

    def test_short_reference(self):
        # literal 'a' (1), short reference (0 0) of length 2 + 0b11 = 5, one byte back (0xff - 256)
        self.assertEqual(fpk.prs(bytes([0b10011000]) + b'a\xff', 6), b'aaaaaa')

    def test_long_reference(self):
        # literals 'a' and 'b' (1 1), long reference (0 1) two bytes back, length 2 + 2 = 4
        reference = struct.pack('>H', (0x2000 - 2) << 3 | 2)
        self.assertEqual(fpk.prs(bytes([0b11010000]) + b'ab' + reference, 6), b'ababab')

    def test_reference_before_the_start_is_refused(self):
        with self.assertRaises(ValueError):
            fpk.prs(bytes([0]) + b'\xff', 2)


class Archive(unittest.TestCase):
    def test_reads_stored_and_compressed_items(self):
        packed = b'\xe0abc'
        first = 16 + 2 * 48
        items = [(b'plain.txt', first, 5, 5), (b'packed.txt', first + 5, len(packed), 3)]
        data = struct.pack('<4I', 0, 2, 16, first + 5 + len(packed))
        data += b''.join(name.ljust(36, b'\0') + struct.pack('<3I', *rest) for name, *rest in items)
        data += b'hello' + packed
        read = {name: fpk.ler(data, *rest) for name, *rest in fpk.itens(data)}
        self.assertEqual(read, {'plain.txt': b'hello', 'packed.txt': b'abc'})


if __name__ == '__main__':
    unittest.main()
