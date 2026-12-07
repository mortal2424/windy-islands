# Приключения енота и капибары · Unity

Игровая сцена переносит Деревню ветров и её окрестности из Godot 0.10.0. Экспорт включает острова, мосты, коллизии, указатели, перья, компас, колокольчики, планер и три костюма для каждого героя. В Unity работают движение, прыжок, восходящие потоки, маяк, смена ведущего героя, спутник, контрольные точки и гардероб.

Откройте `unity-preview` в Unity **6000.0.32f1** с Android Build Support, Android SDK & NDK Tools и OpenJDK. В меню **Приключения** выберите **Создать игровую сцену Unity**, затем **Собрать игровой APK Unity**. Готовый файл появится в `Builds/windy-islands-unity.apk`.

В пакетном режиме команды выполняются по очереди из папки Unity-проекта.

```sh
Unity -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod WindyIslands.Preview.BuildPreview.CreateAdventure -logFile adventure-create.log
Unity -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod WindyIslands.Preview.BuildPreview.BuildAdventureAndroid -logFile adventure-android.log
```

APK предназначен для ARM64 и Android 7.0 или новее. Идентификатор `com.windyislands.unitypreview` позволяет обновлять пробную Unity-сборку и устанавливать её рядом с версией Godot.

## Управление

На телефоне движение задаёт левый стик, камера поворачивается свайпом в средней правой части экрана. Кнопки прыжка и планера работают одновременно со стиком. На клавиатуре используйте WASD или стрелки, пробел для прыжка, G для планера, Q и E для камеры, Tab для смены героя и Esc для паузы.

## Повторный экспорт карты

Карта и костюмы хранятся в `Assets/AdventureData`. Енот и капибара игровой сцены создаются из новых мешей и материалов в `Assets/Editor/NativeAnimals.cs`. Godot нужен только для повторного экспорта карты и костюмов. Из корня репозитория выполните команды ниже с Godot 4.7.2.

```sh
godot --headless --editor --import
godot --headless --script res://unity-preview/Tools/export_preview.gd -- "$PWD/unity-preview/Assets/AdventureData" --world
python3 unity-preview/Tools/verify_export.py unity-preview/Assets/AdventureData
```

## Сцена сравнения графики

Отдельный проект для сравнения графики в Unity 6 и Godot. В сцену перенесены оба героя в своих основных костюмах, фрагмент Деревни ветров и исходная панорама неба. Геометрия и текстуры экспортированы из игры v0.10.0. Свет и материалы шерсти, глаз и ткани настроены для URP. В пробном проекте можно менять ракурс и собрать отдельный APK для сравнения. Управление героями и анимации пока доступны в основной игре.

## Открыть сцену

1. Откройте корень проекта в Unity Hub с Unity **6000.0.32f1** или совместимой версией Unity 6. Дождитесь загрузки пакета URP **17.0.4**.
2. Выберите **Приключения → Создать сцену сравнения**. Команда создаёт сцену Village в Assets/GeneratedPreview. При повторном запуске данные сцены и материалы генерируются заново.
3. Нажмите **Play**. Клавиши **1**, **2** и **3** переключают ракурсы, перетаскивание вращает камеру, колесо мыши приближает её. Экранные кнопки работают с мышью и касанием.

Команда **Приключения → Собрать пробный APK** использует Android Build Support с SDK, NDK и OpenJDK из Unity Hub. Ожидаемый файл находится в Builds/windy-islands-unity-preview.apk. У пробного приложения свой идентификатор, поэтому его можно держать рядом с основной игрой.

Для пакетного режима используйте команду:

    Unity -batchmode -quit -projectPath <проект> -executeMethod WindyIslands.Preview.BuildPreview.Create -logFile -

Для запуска требуется активированный редактор Unity.

## Сравнение

На близких ракурсах можно смотреть на видимость волокон шерсти, блеск глаз и читаемость маски енота. Общий ракурс показывает свет и тени на героях и фасадах. [Кадры основной игры](https://github.com/mortal2424/windy-islands/tree/main/docs/screenshots/v0.10.0)

Команда проверки данных экспорта:

    python3 Tools/verify_export.py

В облачной среде проверены геометрия, ссылки на текстуры и синтаксис C#. Unity Editor здесь недоступен, поэтому рендер и сборка APK в Unity ещё не проверены.
