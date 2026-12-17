# =============================================================================
# Makefile — Razor Enhanced (macOS only)
#
# Prerequisites:
#   - Mono MDK (https://www.mono-project.com/download/stable/), which provides
#     mono, msbuild and the .NET Framework 4.7.2 reference assemblies.
#   - XQuartz (https://www.xquartz.org/) — Mono's WinForms backend on macOS
#     renders through X11. Log out/in after installing XQuartz.
#   - ClassicUO in /Applications/ClassicUO (or select its directory in the
#     Razor Enhanced launcher).
#
# Targets:
#   all     — build the solution in $(CONFIG) mode (default: Debug)
#   build   — same as all
#   restore — restore NuGet packages only
#   run     — build then launch the macOS Razor Enhanced launcher
#   app     — package the build as dist/Razor Enhanced.app
#   install-app — package and install to /Applications (override APP_INSTALL_DIR)
#   clean   — remove build output for the current config
#
# Overrides:
#   CONFIG=Release   make build
#   MONO_PREFIX=/path/to/Mono.framework/Versions/Current   make build
# =============================================================================

# Where the Mono framework lives (standard installer location by default).
MONO_PREFIX    ?= /Library/Frameworks/Mono.framework/Versions/Current

# Make mono/msbuild from that prefix win over anything else on PATH.
export PATH := $(MONO_PREFIX)/bin:$(PATH)

# Mono's fontconfig looks for its configuration in the install prefix.
export FONTCONFIG_PATH := $(MONO_PREFIX)/etc/fonts

# Managed solution (native C++ injection projects are Windows-only and removed).
SLN            := Razor.sln
MSBUILD        := msbuild
BUILD_PLATFORM := x64

CONFIG   ?= Debug
OUT_DIR   = bin/$(BUILD_PLATFORM)/$(CONFIG)
EXE_NAME := RazorEnhanced.exe
EXE_PATH  = $(OUT_DIR)/$(EXE_NAME)

MSBUILD_FLAGS = -p:Configuration=$(CONFIG) "-p:Platform=$(BUILD_PLATFORM)"

# Managed executables require the Mono runtime on macOS.
# MONO_MWF_MAC_FORCE_X11 selects the X11 WinForms backend (the Carbon
# backend was never ported to 64-bit).
# MONO_CONFIG points at a generated machine config that maps gdiplus to
# macos/libgdiplus-x11.dylib (the stock macOS libgdiplus has no X11 support)
# and libX11 to the XQuartz installation.
# DISPLAY: prefer the socket registered by XQuartz with launchd — the
# usual :0 can fail authorization when the machine hostname changes.
RUN_CMD        := mono
LAUNCHD_DISPLAY := $(shell launchctl getenv DISPLAY 2>/dev/null)
ifneq ($(LAUNCHD_DISPLAY),)
RUN_ENV         = MONO_MWF_MAC_FORCE_X11=1 MONO_CONFIG=$(CURDIR)/$(OUT_DIR)/mono-machine.config DISPLAY=$(LAUNCHD_DISPLAY)
else
RUN_ENV         = MONO_MWF_MAC_FORCE_X11=1 MONO_CONFIG=$(CURDIR)/$(OUT_DIR)/mono-machine.config DISPLAY=$${DISPLAY:-:0}
endif

RESTORE_CMD     = $(MSBUILD) $(SLN) -t:Restore -p:RestorePackagesConfig=true $(MSBUILD_FLAGS)

# Mono's MSBuild does not create the intermediate output directory before
# GenerateBindingRedirects runs, so we pre-create it here.
PREP_CMD        = mkdir -p Razor/obj/x64/$(CONFIG)

# Copy the X11-enabled libgdiplus and generate a Mono machine config that
# uses it (plus XQuartz library paths). Symlinks match the names ClassicUO's
# embedded Mono asks for (libgdiplus.0.dylib / libgdiplus.dylib).
POST_CMD        = cp macos/libgdiplus-x11.dylib $(OUT_DIR)/ && \
                  ln -sfn libgdiplus-x11.dylib $(OUT_DIR)/libgdiplus.0.dylib && \
                  ln -sfn libgdiplus-x11.dylib $(OUT_DIR)/libgdiplus.dylib && \
                  sed -e 's|target="[^"]*libgdiplus.dylib"|target="$(CURDIR)/$(OUT_DIR)/libgdiplus-x11.dylib"|g' \
                      -e 's|<dllmap dll="libX11" target="libX11.dylib" os="!windows" />|<dllmap dll="libX11" target="/opt/X11/lib/libX11.6.dylib" os="!windows" />|' \
                      $(MONO_PREFIX)/etc/mono/config > $(OUT_DIR)/mono-machine.config

APP_NAME         = Razor Enhanced
APP_OUT_DIR      = $(CURDIR)/dist
APP_BUNDLE       = $(APP_OUT_DIR)/$(APP_NAME).app
APP_INSTALL_DIR ?= /Applications

.PHONY: all build run clean restore app install-app

all: build

restore:
	$(RESTORE_CMD)

build: restore
	$(PREP_CMD)
	$(MSBUILD) $(SLN) $(MSBUILD_FLAGS)
	$(POST_CMD)

run: build
	cd $(OUT_DIR) && $(RUN_ENV) $(RUN_CMD) $(EXE_NAME)

app: build
	CONFIG=$(CONFIG) MONO_PREFIX="$(MONO_PREFIX)" APP_OUT_DIR="$(APP_OUT_DIR)" \
		$(CURDIR)/macos/package-app.sh

install-app: app
	rm -rf "$(APP_INSTALL_DIR)/$(APP_NAME).app"
	/usr/bin/ditto "$(APP_BUNDLE)" "$(APP_INSTALL_DIR)/$(APP_NAME).app"
	@echo "Installed: $(APP_INSTALL_DIR)/$(APP_NAME).app"

clean:
	$(MSBUILD) $(SLN) /t:Clean $(MSBUILD_FLAGS)
