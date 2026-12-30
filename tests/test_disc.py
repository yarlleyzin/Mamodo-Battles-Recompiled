"""Tests for recursos/disc.py. Every image here is built by the test itself: no game data is used."""
import contextlib
import io
import os
import struct
import sys
import tempfile
import unittest
import zipfile

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'recursos'))

import disc

S = disc.SECTOR


def record(name, sector, size, folder=False):
    data = bytearray(33) + name + (b'' if len(name) % 2 else b'\0')
    data[0] = len(data)
    struct.pack_into('<I', data, 2, sector)
    struct.pack_into('<I', data, 10, size)
    data[25] = 2 if folder else 0
    data[32] = len(name)
    return bytes(data)


def iso(root, extra=()):
    """A tiny ISO 9660 image: descriptor at sector 16, root directory at 18, `extra` sectors from 19 on."""
    pvd = bytearray(S)
    pvd[:6] = b'\x01CD001'
    pvd[40:72] = b'TEST'.ljust(32)
    sectors = 19 + len(extra)
    struct.pack_into('<I', pvd, 80, sectors)
    struct.pack_into('<I', pvd, 158, 18)
    struct.pack_into('<I', pvd, 166, S)
    parts = [bytes(16 * S), bytes(pvd), bytes(S), b''.join(root).ljust(S, b'\0')] + [e.ljust(S, b'\0') for e in extra]
    return b''.join(parts)


class DiscTest(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = folder.name

    def path(self, name, data=None):
        path = os.path.join(self.folder, name)
        if data is not None:
            with open(path, 'wb') as out:
                out.write(data)
        return path

    def read(self, name):
        with open(self.path(name), 'rb') as file:
            return file.read()

    def open_image(self, data):
        image = disc.Image(self.path('test.iso', data))
        self.addCleanup(image.file.close)
        return image

    def quiet(self, function, *args):
        with contextlib.redirect_stdout(io.StringIO()), contextlib.redirect_stderr(io.StringIO()):
            return function(*args)


class Reading(DiscTest):
    def test_lists_files_in_folders(self):
        image = self.open_image(iso([record(b'A.BIN;1', 19, 5), record(b'DATA', 20, S, True)],
                                    [b'hello', record(b'B.BIN;1', 21, 3), b'abc']))
        self.assertEqual([(p, size) for p, _, _, size in image.files()], [('A.BIN', 5), ('DATA/B.BIN', 3)])
        self.assertEqual(image.find('data\\b.bin')[0], 'DATA/B.BIN')
        self.assertIsNone(image.find('MISSING'))

    def test_extracts_the_exact_bytes(self):
        image = self.open_image(iso([record(b'A.BIN;1', 19, 5)], [b'hello']))
        self.quiet(disc.extract, image, self.path('out'), [], 0)
        self.assertEqual(self.read('out/A.BIN'), b'hello')

    def test_something_else_is_not_an_image(self):
        path = self.path('test.iso', bytes(20 * S))
        with self.assertRaises(SystemExit):
            disc.Image(path)


class DamagedImages(DiscTest):
    def test_names_that_leave_the_folder_are_left_out(self):
        image = self.open_image(iso([record(n, 19, 1) for n in (b'..', b'../X', b'..\\X', b'C:X', b'OK')], [b'x']))
        self.assertEqual([e[0] for e in self.quiet(lambda: list(image.files()))], ['OK'])

    def test_inside(self):
        self.assertTrue(disc.inside(self.folder, 'a/b'))
        self.assertFalse(disc.inside(self.folder, '../b'))

    def test_a_folder_that_points_to_itself_ends(self):
        image = self.open_image(iso([record(b'LOOP', 18, S, True), record(b'A', 19, 1)], [b'x']))
        self.assertEqual([e[0] for e in image.files()], ['A'])

    def test_a_truncated_file_is_removed(self):
        image = self.open_image(iso([record(b'A', 19, 5 * S)], [b'x']))
        with self.assertRaises(SystemExit):
            image.copy(image.find('A'), self.path('A'))
        self.assertFalse(os.path.exists(self.path('A')))


class ToIso(DiscTest):
    def raw(self, mode, payloads):
        """A raw CD track: sync, header and, in mode 2, a subheader before the data of each sector."""
        head = disc.SYNC + b'\0\0\0' + bytes([mode]) + (bytes(8) if mode == 2 else b'')
        return b''.join((head + p.ljust(S, b'\0')).ljust(disc.RAW_SECTOR, b'\0') for p in payloads)

    def test_cuts_the_data_out_of_raw_sectors_and_stops_at_audio(self):
        for mode in (1, 2):
            with self.subTest(mode=mode):
                source = self.path('cd.bin', self.raw(mode, [b'one', b'two']) + b'\x55' * disc.RAW_SECTOR)
                disc.to_iso(source, self.path('cd.iso'))
                self.assertEqual(self.read('cd.iso'), b'one'.ljust(S, b'\0') + b'two'.ljust(S, b'\0'))

    def test_a_cue_with_spaces_in_the_name(self):
        self.path('my disc.bin', self.raw(1, [b'one']))
        disc.to_iso(self.path('my disc.cue', b'FILE "my disc.bin" BINARY\n'), self.path('cd.iso'))
        self.assertEqual(self.read('cd.iso'), b'one'.ljust(S, b'\0'))

    def test_the_biggest_iso_of_a_zip(self):
        with zipfile.ZipFile(self.path('disc.zip'), 'w') as archive:
            archive.writestr('small.iso', b'small')
            archive.writestr('big.iso', b'the big one')
        disc.to_iso(self.path('disc.zip'), self.path('cd.iso'))
        self.assertEqual(self.read('cd.iso'), b'the big one')

    def test_a_failure_leaves_no_partial_file(self):
        with self.assertRaises(SystemExit):
            disc.to_iso(self.path('bad.cue', b'FILE "missing.bin" BINARY\n'), self.path('cd.iso'))
        self.assertEqual(os.listdir(self.folder), ['bad.cue'])


if __name__ == '__main__':
    unittest.main()
