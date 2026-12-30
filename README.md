# laorskt-overlay (간식창고 마력주입 오버레이)

로스트아크 **마력주입 리롤 판단**을 도와주는 초경량 Windows 오버레이 도구입니다.  
게임 프로세스·메모리·파일은 일절 건드리지 않고, **단축키 1회 화면 캡처 + Windows 내장 한국어 OCR + RGB 색상 판별**로만 동작합니다.

## 특징
- **초저자원**: 상시 스트림/폴링 없음 (`F8` 입력 시 1회만 동작, 평소 CPU `0%`)
- **Click-Through 오버레이**: 마우스 클릭이 그대로 게임으로 통과 (`WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE`)
- **간식창고 웹과 100% 동일 로직**: `종결` / `리롤 추천` / `애매 (비추)` / `재주입`, `SSS~C` 등급(기대 시도수 단조 일치), 1순위 리롤 추천 `%`
- **실시간 시세 연동**: 실행 시 `https://laorskt.pages.dev/api/magic-prices`에서 장신구/보구 마력핵 최저가 자동 갱신

## 사용 방법
1. 로스트아크를 **전체 창모드(Borderless)** 로 실행합니다.
2. `LaorsktOverlay.exe`를 실행합니다.
3. **`F9`**: 마력주입 6칸(좌 옵션 3칸 + 우 등급 3칸) 영역을 드래그해 최초 1회 저장합니다.
4. **`F8`**: 현재 마력주입 상태를 즉시 판독하고 게임 위에 툴팁을 띄웁니다.
5. **`ESC`**: 오버레이 툴팁을 즉시 숨깁니다. (기본 6초 후 자동 숨김)

## 빌드 방법
### 방법 1: GitHub Actions 자동 빌드 (권장)
`main` 브랜치에 push되면 `.github/workflows/build.yml`이 `windows-latest`에서 단일 실행파일(`LaorsktOverlay.exe`)을 자동 빌드해 Artifacts에 업로드합니다.

### 방법 2: Windows 로컬 빌드 (.NET 8 SDK)
```powershell
dotnet publish LaorsktOverlay.csproj -c Release -r win-x64 --self-contained true -o publish
```

## 주의사항
- 입력 자동화/매크로 기능이 없는 **단순 표시용** 프로그램이지만, 제3자 화면 오버레이 사용 여부에 대한 최종 판단과 책임은 사용자에게 있습니다.
- Windows에 **한국어 언어팩(OCR)** 이 설치되어 있어야 텍스트 인식률이 가장 높습니다. (미설치/저해상도 시에도 RGB 색상 보조 판별이 동작합니다.)
