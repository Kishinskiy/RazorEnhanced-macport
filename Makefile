# =============================================================================
# Makefile — Razor Enhanced (macOS only)
#
# Prerequisites:
#   - Mono MDK (https://www.mono-project.com/download/stable/), which provides
#     the .NET Framework 4.7.2 reference assemblies and runtime libraries.
#   - Xcode command line tools (swiftc, SwiftUI/AppKit) for the native macOS UI.
#   - ClassicUO in /Applications/ClassicUO (or select its directory in the
#     Razor Enhanced launcher).
#
# Targets:
#   all     — build the solution in $(CONFIG) mode (default: Debug)
#   build   — same as all
#   restore — restore NuGet packages only
#   run     — build the native macOS app and open the launcher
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

# The macOS UI is hosted by the native SwiftUI/AppKit helper app. The plugin
# keeps WinForms as a headless object model and needs no X11/XQuartz.

RESTORE_CMD     = $(MSBUILD) $(SLN) -t:Restore -p:RestorePackagesConfig=true $(MSBUILD_FLAGS)

# Mono's MSBuild does not create the intermediate output directory before
# GenerateBindingRedirects runs, so we pre-create it here.
PREP_CMD        = mkdir -p Razor/obj/x64/$(CONFIG)

# Copy Mono's stock CoreGraphics libgdiplus. Symlinks match the names
# ClassicUO's embedded Mono asks for (libgdiplus.0.dylib / libgdiplus.dylib).
POST_CMD        = rm -f $(OUT_DIR)/mono-machine.config $(OUT_DIR)/libgdiplus-x11.dylib $(OUT_DIR)/libgdiplus.0.dylib $(OUT_DIR)/libgdiplus.dylib && \
                  cp -L "$(MONO_PREFIX)/lib/libgdiplus.0.dylib" $(OUT_DIR)/libgdiplus.0.dylib && \
                  ln -sfn libgdiplus.0.dylib $(OUT_DIR)/libgdiplus.dylib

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

run: app
	open "$(APP_BUNDLE)"

app: build
	CONFIG=$(CONFIG) MONO_PREFIX="$(MONO_PREFIX)" APP_OUT_DIR="$(APP_OUT_DIR)" \
		$(CURDIR)/macos/package-app.sh

install-app: app
	rm -rf "$(APP_INSTALL_DIR)/$(APP_NAME).app"
	/usr/bin/ditto "$(APP_BUNDLE)" "$(APP_INSTALL_DIR)/$(APP_NAME).app"
	@echo "Installed: $(APP_INSTALL_DIR)/$(APP_NAME).app"

clean:
	$(MSBUILD) $(SLN) /t:Clean $(MSBUILD_FLAGS)
