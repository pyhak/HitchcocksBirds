"""Run an existing managed compiler in the local Unity Mono runtime (Linux x64)."""
import ctypes as c
import os
import sys

root = os.environ["GAME_DIR"] + "/7DaysToDie_Data"
lib = root + "/MonoBleedingEdge/x86_64"
mono = c.CDLL(lib + "/libmonobdwgc-2.0.so", mode=c.RTLD_GLOBAL)


def call(name, result, *args):
    function = getattr(mono, "mono_" + name)
    function.restype = result
    return function(*args)


pointer = c.c_void_p
call("set_dirs", None, os.fsencode(lib), os.fsencode(root + "/MonoBleedingEdge/etc"))
call("config_parse_memory", None,
     b'<configuration><dllmap dll="System.Native" target="libmono-native.so"/></configuration>')
domain = pointer(call("jit_init_version", pointer, b"compiler", b"v4.0.30319"))
if not domain:
    sys.exit("Mono init failed")
argv = (c.c_char_p * len(sys.argv))(*map(os.fsencode, sys.argv[1:]), None)
assembly = pointer(call("domain_assembly_open", pointer, domain, argv[0]))
if not assembly:
    sys.exit("Cannot open managed executable")
sys.exit(call("jit_exec", c.c_int, domain, assembly, len(sys.argv) - 1, argv))
