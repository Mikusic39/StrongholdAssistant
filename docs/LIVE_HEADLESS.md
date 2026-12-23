# LiveHeadless（无头商店建议服务）

本项目新增 `StrongholdAssistant.LiveHeadless`，只复用高雅 `ShopPolicy` 的状态编码和 ONNX 推理，不启动 WPF、WebView2、OCR、游戏窗口或自动操作。

## 启动

```powershell
dotnet run --project src/StrongholdAssistant.LiveHeadless/StrongholdAssistant.LiveHeadless.csproj
```

服务只监听：`http://127.0.0.1:8765`

模型和 `catalog.json` / `preview.json` 从仓库 `data/models/garrison-sp3/` 读取；不依赖已安装发布目录。

## API

- `GET /health`：服务状态和模型 ID。
- `POST /state`：保存一份 `CanonicalLiveState`，返回 `accepted`。
- `POST /shop-advice`：接受状态请求体；请求体为空时使用最近一次 `/state`。单人 `mode_single_1..20` + `V3_1/V3_1_1` 才会进入 ShopPolicy；不满足返回 `unavailable` 和明确 `missingInputs`。
- `POST /economy`：当前阶段占位，返回 `unavailable/notImplemented`。
- `POST /lineup`：当前阶段占位，返回 `unavailable/notImplemented`。

## CanonicalLiveState 契约

请求体与 AL fork `src/guidance/canonical.ts` 的 `CanonicalState` 同形：

- `meta`：`gameVersion / modeId / mapId / round / hp / initialHp / deployCap / gold / level / price / strategyId / bossId`
- `units: { board, bench }`、`summons`、`bonds`（`id` 为 AL 的 `yanShip` 等 Ship ID）、`shop`（AL `ShopCell[]`）、`history`
- 可选 `context` 扩展：`targets.mainCovenant / secondCovenant`、`shopSlots`（6 格影子商店，含 `bought`）、`equipmentSlot`、`actions/buys/refreshes/roundActionsComplete`、`refreshCost/frozen`、`enemies`、`losses/leaks`
- 服务会把 `mapId` 的 `act3autochess_` 前缀去掉、把 AL `char/item` 商店类型转成 `operator/equipment`、用 `data/covenant_ship_map.json` 把 `yanShip` 等转成高雅 `productId`
- 目标主盟约/副盟约必须由 `context.targets` 提供；服务不会猜测阵容或盟约
- AL `shop` 原样数组缺少已购标记/固定 6 格时，请用 `context.shopSlots` 传入影子商店；否则会返回 `shopSlots` / `shopLayout` 缺失

## 验证

```powershell
dotnet build src/StrongholdAssistant.LiveHeadless/StrongholdAssistant.LiveHeadless.csproj
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/test-live-headless.ps1
dotnet test src/StrongholdAssistant.Tests/StrongholdAssistant.Tests.csproj --no-restore
```

合成测试覆盖：与 AL 同形的 `CanonicalLiveState` + `context` 扩展、health/state、单人 `V3_1_1` 商店建议（`ready`）、缺目标盟约/商店布局/刷新费用、多人模式拒绝和不兼容版本拒绝。

## 设计边界

- 无头项目只引用 `ASPAssistant.Core` 和 ONNX Runtime，并链接复用高雅已有 `ShopPolicy.cs`；不引用 `StrongholdAssistant.Host`，因此不会启动 WebView2 或 OCR。
- 原版 Host/WPF/WebView2/OCR 路径未改动。
- `/economy` 和 `/lineup` 只是明确的不可用占位，后续阶段再实现。
- 只读给建议，不执行点击、键鼠、进程注入或内存修改。
