# Ветрята · проект Unity

В этой папке находится Android-версия игры «Ветрята». Основная карта была перенесена из Godot. Сад фонарей, жители, модели героев, гардероб и рюкзаки с планерами строятся в Unity.

## Сборка

Откройте проект в Unity **6000.0.32f1** с модулями **Android Build Support**, **Android SDK & NDK Tools** и **OpenJDK**. В меню **«Приключения»** последовательно выберите **«Создать игровую сцену Unity»** и **«Собрать игровой APK Unity»**. APK появится в `Builds/vetryata.apk`.

Для пакетной сборки выполните эти команды из папки проекта или подставьте полный путь к редактору вместо `Unity`.

```sh
Unity -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod WindyIslands.Preview.BuildPreview.CreateAdventure -logFile adventure-create.log
Unity -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod WindyIslands.Preview.BuildPreview.BuildAdventureAndroid -logFile adventure-android.log
```

Приложение предназначено для Android 7.0+ и ARM64. Для обновления Android проверяет идентификатор `com.windyislands.unitypreview`, сертификат подписи и номер сборки. Опубликованную Unity-версию подписывают тем же ключом, что и предыдущие тестовые сборки. Сохраняйте этот ключ вне репозитория и храните его резервную копию. Сборка с новым ключом потребует отдельной миграции установленного приложения.

По умолчанию Unity использует отладочный ключ текущего пользователя. Для сборки с сохранённым ключом установите переменные окружения `VETRYATA_ANDROID_KEYSTORE`, `VETRYATA_ANDROID_KEY_ALIAS`, `VETRYATA_ANDROID_KEYSTORE_PASSWORD` и `VETRYATA_ANDROID_KEY_PASSWORD`. Перед публикацией сравните SHA-256 сертификата с предыдущим APK через `apksigner verify --print-certs`.

## Публикация обновлений

1. Задайте новую версию в `ReleaseVersion` и увеличьте `BuildVersionCode` в [VillageAppearance.cs](Assets/Scripts/VillageAppearance.cs).
2. Соберите APK. Проверьте `versionName`, `versionCode`, имя пакета и подпись. Установите APK поверх предыдущего релиза на тестовом телефоне.
3. Опубликуйте GitHub Release с тегом `v<версия>` и вложением `vetryata.apk`. Дождитесь, пока APK станет доступен по публичной ссылке релиза.
4. Обновите [updates/android.json](../updates/android.json) в `main`. Поля `version` и `version_code` должны совпадать с APK, а поле `sha256` должно содержать SHA-256 опубликованного файла. Приложение читает этот файл при запуске и по кнопке «Обновления». Для более новой версии оно открывает страницу загрузки нужного APK.

Первая стабильная версия также доступна через прежний канал Unity Preview, чтобы существующие тестовые установки могли перейти на неё.

## Экспорт базовой карты

Геометрия базовой карты хранится в `Assets/AdventureData`. Генератор нового острова и жителей находится в [VillageLiving.cs](Assets/Editor/VillageLiving.cs). Для повторного экспорта базовой карты из Godot 4.7.2 выполните из корня репозитория:

```sh
godot --headless --editor --import
godot --headless --script res://unity-preview/Tools/export_preview.gd -- "$PWD/unity-preview/Assets/AdventureData" --world
python3 unity-preview/Tools/verify_export.py unity-preview/Assets/AdventureData
```

Для сравнения графики меню **«Приключения»** также содержит команды **«Создать сцену сравнения»** и **«Собрать пробный APK»**.
