# =============================================================================
# Makefile — RazorEnhanced cross-platform build
#
# Targets:
#   all     — build the solution in $(CONFIG) mode (default: Debug)
#   build   — same as all
#   restore — restore NuGet packages only
#   run     — build then launch the binary
#   clean   — remove build output for the current config
#
# Overrides (pass on command line):
#   CONFIG=Release   make build
#   MONO_PREFIX=/path/to/Mono.framework/Versions/Current   make build   (macOS)
# =============================================================================

# Detect OS and pull in platform-specific variables.
# On Windows, the environment variable OS is set to "Windows_NT".
ifeq ($(OS),Windows_NT)
    include Makefile.windows
else ifeq ($(shell uname -s),Darwin)
    include Makefile.macos
else
    include Makefile.linux
endif

# ---------------------------------------------------------------------------
# Common variables (defined after include so OS files can be overridden via
# recursive = assignment, which defers expansion to use time)
# ---------------------------------------------------------------------------
CONFIG   ?= Debug
EXE_NAME := RazorEnhanced.exe
EXE_PATH  = $(OUT_DIR)/$(EXE_NAME)

# msbuild flags shared by build and clean targets
MSBUILD_FLAGS = -p:Configuration=$(CONFIG) "-p:Platform=$(BUILD_PLATFORM)"

# Optional package restore step (platform files may override; default: none)
RESTORE_CMD ?= @true

# Optional environment for the run target (platform files may override)
RUN_ENV ?=

# Optional post-build step (platform files may override; default: none)
POST_CMD ?= @true

# ---------------------------------------------------------------------------
# Targets
# ---------------------------------------------------------------------------
.PHONY: all build run clean restore

all: build

restore:
	$(RESTORE_CMD)

build: restore
	$(PREP_CMD)
	$(MSBUILD) $(SLN) $(MSBUILD_FLAGS)
	$(POST_CMD)

run: build
	cd $(OUT_DIR) && $(RUN_ENV) $(RUN_CMD) $(EXE_NAME)

clean:
	$(MSBUILD) $(SLN) /t:Clean $(MSBUILD_FLAGS)