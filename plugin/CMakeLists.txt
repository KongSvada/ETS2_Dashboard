# Builds the SCS telemetry plugin (scs-telemetry.dll) used by ETS2/ATS.
# Source: RenCloud/scs-sdk-plugin (MIT) + SCS SDK (MIT-style). See LICENSE files in this folder.
cmake_minimum_required(VERSION 3.20)
project(scs_telemetry CXX)

add_library(scs-telemetry SHARED
  scs-telemetry/src/log.cpp
  scs-telemetry/src/scs_gameplay_event_handlers.cpp
  scs-telemetry/src/scs_telemetry.cpp
  scs-telemetry/src/scs_config_handlers.cpp
  scs-telemetry/src/sharedmemory.cpp
  scs-telemetry/scs-telemetry.def)

target_include_directories(scs-telemetry PRIVATE scs_sdk/include scs-telemetry/inc)
target_compile_definitions(scs-telemetry PRIVATE WIN32 NDEBUG _WINDOWS _USRDLL TELEMETRY_EXPORTS UNICODE _UNICODE _CRT_SECURE_NO_WARNINGS)
# Static C runtime: no Visual C++ redistributable needed on the player's PC.
set_property(TARGET scs-telemetry PROPERTY MSVC_RUNTIME_LIBRARY "MultiThreaded")
