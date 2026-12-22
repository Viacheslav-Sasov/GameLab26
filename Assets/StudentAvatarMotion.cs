using UnityEngine;

internal sealed partial class StudentAvatar
{
    private sealed class Arm
    {
        public Transform Upper, Lower, Hand, Fingers;
        public Vector3 Wrist;
    }

    private Arm left, right;
    private float putAway, reaction, labChange;
    private int lastLab, lastPenalty;
    private string lastNote;
    private bool hadPhone;
    private Vector3 PhoneHome => new(keyCenter - .335f, desktop + .009f, keyDepth - .012f);

    private Arm CreateArm(int side)
    {
        var arm = new Arm();
        Color cuff = shirt * .72f;
        shape.Loft(shirt, (-.05f, .032f, .037f, 0), (0, .075f, .079f, 0),
            (.08f, .066f, .068f, 0), (.24f, .055f, .054f, 0), (.3f, .048f, .047f, 0), (.326f, .025f, .023f, 0));
        if (!hoodie)
        {
            shape.Bar(Cream, new(0, .177f, 0), new(0, .194f, 0), .062f);
            shape.Bar(cuff, new(0, .199f, 0), new(0, .21f, 0), .061f);
        }
        arm.Upper = Part(transform, "Рука", Vector3.zero);
        shape.Loft(shirt, (-.035f, .023f, .024f, 0), (.005f, .053f, .052f, 0),
            (.08f, .056f, .053f, 0), (.213f, .04f, .04f, 0), (.234f, .043f, .044f, 0));
        shape.Bar(cuff, new(0, .23f, 0), new(0, .266f, 0), .036f);
        shape.Bar(skin, new(0, .259f, 0), new(0, .29f, 0), .028f);
        arm.Lower = Part(transform, "Предплечье", Vector3.zero);
        shape.Oval(skin, new(0, 0, .033f), new(.042f, .025f, .057f));
        shape.Oval(skin, new(-side * .037f, -.008f, .05f), new(.014f, .014f, .034f), 0, 17);
        arm.Hand = Part(transform, "Ладонь", Vector3.zero);
        for (int i = 0; i < 4; i++)
            shape.Oval(skin, new(side * (i - 1.5f) * .018f, 0, .022f), new(.0095f, .011f, i == 3 ? .025f : .034f));
        arm.Fingers = Part(arm.Hand, "Пальцы", new(0, -.006f, .069f));
        return arm;
    }

    private void LateUpdate()
    {
        if (!computer || Time.deltaTime <= 0) return;
        var record = computer.Record;
        if (record != null)
        {
            if (hadPhone && !record.PhoneOnDesk) putAway = 1.65f;
            if (record.ExtraVariants > lastPenalty || (record.Note != null && record.Note != lastNote))
                reaction = 2.8f;
            if (record.Lab > 0 && record.Lab != lastLab) labChange = 2f;
            lastPenalty = record.ExtraVariants;
            lastLab = record.Lab;
            lastNote = record.Note;
            hadPhone = record.PhoneOnDesk;
        }
        Animate(1 - Mathf.Exp(-10 * Time.deltaTime), Time.time);
        putAway = Mathf.Max(0, putAway - Time.deltaTime);
        reaction = Mathf.Max(0, reaction - Time.deltaTime);
        labChange = Mathf.Max(0, labChange - Time.deltaTime);
    }

    private void Animate(float blend, float time)
    {
        float t = time + phase;
        float breath = Mathf.Sin(t * 1.65f);
        float glance = Mathf.Sin(t * 1.2f);
        float progress = computer.Progress;
        float lean = 7, pitch = 5, yaw = 0, roll = 0, type = 0, click = 0;
        float keys = desktop + .066f;
        Vector3 home = new(keyCenter, keys, keyDepth - .085f);
        Vector3 l = home + Vector3.left * .115f;
        Vector3 r = home + Vector3.right * .095f;
        Vector3 mouse = home + new Vector3(.35f, .012f, .064f);
        Vector3 lap = new(-.124f, .603f, .148f);
        Quaternion rightRotation = Quaternion.identity;
        switch (computer.Activity)
        {
            case 0: // Лабораторная
                type = progress < .2f || progress > .88f ? 0 : 11;
                pitch = type > 0 ? 8 + 5 * glance : 3;
                if (progress > .88f) { r = mouse; click = 4; }
                break;
            case 1: // Чтение методички и прокрутка страниц
                lean = 12;
                pitch = 15 * Mathf.Repeat(progress * 5, 1) - 6;
                yaw = 6 * Mathf.Sin(t * 3);
                l = lap;
                r = mouse;
                click = 2;
                break;
            case 2: // Отчёт
                lean = 6;
                type = Mathf.Sin(t * 1.4f) > -.6f ? 8 : 0;
                pitch = type > 0 ? 12 : 1;
                r.x += .048f * glance;
                break;
            case 3: // Отправка работы
            case 11: // Неудачная попытка отправки
                r = mouse;
                click = 3;
                if (progress >= .6f)
                {
                    lean = 0;
                    yaw = 24;
                    r = new(.32f + .047f * Mathf.Sin(t * 6), shoulderHeight + .81f, .17f);
                    rightRotation = Quaternion.Euler(-87, 0, 0);
                    click = 0;
                }
                break;
            case 4: // Поиск строки в таблице
                lean = 11;
                yaw = 12 * glance;
                pitch = 6 + 4 * Mathf.Floor(progress * 5);
                r = mouse + Vector3.right * (.04f * glance);
                break;
            case 5: // Запрос к ИИ и ожидание ответа
                bool asking = progress < .16f || (progress > .6f && progress < .76f);
                type = asking ? 12 : 0;
                lean = asking ? 10 : 1;
                roll = asking ? 0 : 9;
                if (!asking) l = lap;
                break;
            case 6: // Просмотр почты и скачивание
                yaw = progress < .6f ? -8 : 8;
                r = mouse + Vector3.forward * (.024f * glance);
                click = progress > .54f && progress < .65f ? 9 : 0;
                l = lap;
                break;
            case 7: // Вставка готового кода
                l.x -= .068f;
                r = mouse;
                type = Mathf.Sin(t * 2) > .5f ? 6 : 0;
                yaw = 32 * Mathf.Pow(Mathf.Max(0, glance), 6);
                break;
            case 8: // Управление змейкой
                lean = 14 + 2 * glance;
                roll = 6 * Mathf.Sin(t * 2);
                yaw = 8 * glance;
                r.x += .102f;
                type = 16;
                break;
            case 9: // Рисование мышью
                lean = 10;
                roll = -7;
                yaw = 7 * glance;
                r = mouse + new Vector3(.055f * glance, 0, .041f * Mathf.Cos(t * 2.4f));
                click = 1;
                break;
            case 10: // Бездействие
            case 12: // Незавершённая лабораторная
                lean = -6;
                yaw = 41 * Mathf.Sin(t * .58f);
                pitch = -4 + 8 * breath;
                l = lap;
                r = new(.18f, .61f, .145f);
                break;
        }

        if (reaction > 0 || labChange > 0)
        {
            type = click = 0;
            lean = reaction > 0 ? 13 : 4;
            pitch = reaction > 0 ? 9 + 6 * Mathf.Sin(reaction * 6) : 1;
            yaw = reaction > 0 ? 0 : 18 * Mathf.Sin(labChange * 2);
            roll = 0;
            r = mouse;
            rightRotation = Quaternion.identity;
            l = home + Vector3.left * .12f;
        }

        bool locked = computer.Record?.Locked == true;
        if (locked)
        {
            type = click = 0;
            lean = -5;
            yaw = 10 * glance;
            pitch = 2;
            roll = 0;
            l = lap;
            r = new(.18f, .61f, .145f);
            rightRotation = Quaternion.identity;
        }
        if (computer.Record != null && computer.Record.NoiseUntil > time)
        {
            type = click = 0;
            yaw = 35f * Mathf.Sin(t * 2);
            r = new(.36f, shoulderHeight + .55f + .08f * glance, .22f);
            l = lap;
        }
        if (computer.Record != null && computer.Record.AttentionUntil > time)
        {
            Vector3 teacher = transform.InverseTransformPoint(new Vector3(-.1f, 1.34f, -1.223f));
            yaw = Mathf.Clamp(Mathf.Atan2(teacher.x, teacher.z) * Mathf.Rad2Deg, -78f, 78f);
            type = click = 0;
            l = lap;
            r = new(.18f, .61f, .145f);
        }

        bool showPhone = hadPhone || putAway > 0;
        if (phone.gameObject.activeSelf != showPhone) phone.gameObject.SetActive(showPhone);
        if (putAway > 0)
        {
            type = 0;
            pitch = 24;
            yaw = -24;
            lean = 13;
            float pull = Mathf.SmoothStep(0, 1, (1.24f - putAway) / .72f);
            float lower = Mathf.SmoothStep(0, 1, (.58f - putAway) / .55f);
            Vector3 pocket = new(-.229f, .51f, .07f);
            Vector3 lifted = Vector3.Lerp(PhoneHome, new(-.26f, desktop + .12f, .12f), pull);
            lifted.y += .08f * Mathf.Sin(pull * Mathf.PI);
            phone.localPosition = Vector3.Lerp(lifted, pocket, lower);
            phone.localRotation = Quaternion.Euler(0, 0, lower * 80);
            l = phone.localPosition + phone.localRotation * new Vector3(0, .028f, -.047f);
            if (putAway < 1.24f) left.Wrist = l;
        }
        else if (hadPhone)
        {
            phone.localPosition = PhoneHome;
            phone.localRotation = Quaternion.identity;
            if (!locked && computer.Activity == 10 && reaction <= 0 && labChange <= 0)
            {
                lean = 12;
                pitch = 24;
                yaw = -25;
                l = PhoneHome + new Vector3(0, .041f, -.08f);
                type = 4;
            }
        }

        if (computer.Record != null && computer.Record.RollCallUntil > time)
        {
            type = click = 0; lean = 0; pitch = 0; yaw = 20;
            r = new(.32f, shoulderHeight + .81f, .17f);
            rightRotation = Quaternion.Euler(-87, 0, 0);
        }

        spine.localPosition = new Vector3(0, .492f + breath * .0035f, .026f);
        spine.localRotation = Quaternion.Slerp(spine.localRotation, Quaternion.Euler(lean, yaw * .21f, roll * .25f), blend);
        head.localRotation = Quaternion.Slerp(head.localRotation,
            Quaternion.Euler(pitch - lean * .5f + breath, yaw + 2 * glance, roll), blend);
        AnimateFace(t, blend, yaw, pitch);

        float tap = Mathf.Sin(t * type);
        l.y += .009f * tap;
        if (click == 0 && type > 0 && computer.Activity != 7 && computer.Activity != 10) r.y -= .009f * tap;
        Reach(left, -1, l, putAway > 0 ? phone.localRotation : Quaternion.identity, tap, blend);
        float rightTap = click > 0 ? Mathf.Sin(t * click) : -tap;
        Reach(right, 1, r, rightRotation, rightTap, blend);
    }

    private void AnimateFace(float time, float blend, float yaw, float pitch)
    {
        float blink = Mathf.Repeat(time, 3.2f + computer.Number * .12f);
        float open = Mathf.Clamp(Mathf.Abs(blink - .085f) * 12, .05f, 1);
        float surprise = Mathf.SmoothStep(0, 1, (reaction - 2) / .55f);
        float focus = computer.Activity == 8 || computer.Activity == 1 ? 1 : 0;
        if (reaction > 0) focus = 1 - surprise;
        float lift = surprise * .009f - focus * .004f;
        brows.localPosition = Vector3.Lerp(brows.localPosition, new Vector3(0, .124f + lift, 0), blend);
        eyes.localScale = new Vector3(1, open * (1 + surprise * .25f - focus * .16f), 1);
        Vector3 gaze = new(Mathf.Clamp(yaw * .00012f, -.003f, .003f), .101f - pitch * .00016f, 0);
        eyes.localPosition = Vector3.Lerp(eyes.localPosition, gaze, blend);
    }

    // Solve the elbow in seat space, with the bend directed out and away from the worktop.
    private void Reach(Arm arm, int side, Vector3 target, Quaternion rotation, float tap, float blend)
    {
        Vector3 shoulder = spine.localPosition + spine.localRotation * new Vector3(side * shoulderWidth, shoulderHeight, 0);
        arm.Wrist = Vector3.Lerp(arm.Wrist, target, blend);
        Vector3 reach = arm.Wrist - shoulder;
        float raised = Mathf.InverseLerp(.84f, 1.21f, arm.Wrist.y);
        float tucked = Mathf.InverseLerp(.35f, .13f, arm.Wrist.z);
        Vector3 direction = new(side * Mathf.Lerp(.85f, .25f, tucked), -1, -.38f - tucked);
        direction = Vector3.Lerp(direction, new Vector3(side * .7f, -.2f, .25f), raised);
        Vector3 pole = Vector3.ProjectOnPlane(direction, reach).normalized;
        float bend = Mathf.Sqrt(Mathf.Max(0, .29f * .29f - reach.sqrMagnitude * .25f));
        Vector3 elbow = shoulder + reach * .5f + pole * bend;
        Segment(arm.Upper, shoulder, elbow, .30f);
        Segment(arm.Lower, elbow, arm.Wrist, .28f);
        arm.Hand.localPosition = arm.Wrist;
        arm.Hand.localRotation = Quaternion.Slerp(arm.Hand.localRotation, rotation, blend);
        arm.Fingers.localRotation = Quaternion.Euler(15 + tap * 14, 0, 0);
    }

    private static void Segment(Transform bone, Vector3 from, Vector3 to, float length)
    {
        bone.localPosition = from;
        bone.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        bone.localScale = new Vector3(1, (to - from).magnitude / length, 1);
    }
}
